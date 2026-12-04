using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

sealed partial class Contrato
{
    private async Task<object[]> MiembrosJson(Iniciativa i)
    {
        var equipo = Equipo(i).ToArray();
        var ids = equipo.Select(u => u.Id).ToArray();
        var usuarios = await Usuarios().AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        var activos = i.Miembros.Where(m => m.EstadoParticipacion == "Activo").ToDictionary(m => m.UsuarioId);
        return equipo.Select(u =>
        {
            activos.TryGetValue(u.Id, out var miembro);
            return (object)new
            {
                usuarioId = u.PublicId, nombre = u.Nombre, apellido1 = u.Apellido1, apellido2 = u.Apellido2, carrera = u.Carrera,
                competencias = CompetenciasJson(usuarios[u.Id].Competencias),
                rol = i.PropietarioId == u.Id ? "Propietario" : miembro?.Rol,
                fechaIncorporacion = i.PropietarioId == u.Id ? i.FechaCreacion : miembro?.FechaIncorporacion
            };
        }).ToArray();
    }

    public async Task<Resultado> ListarMiembros(string id)
    {
        var uid = (await Autenticar(false))?.UsuarioId;
        var key = ValidarId(id);
        var i = await Visibles(Iniciativas().AsNoTracking(), uid).SingleOrDefaultAsync(x => x.PublicId == key)
            ?? throw Ausente("La iniciativa no existe o no tiene acceso.");
        if (i.Visibilidad == "Restringida" && !Integra(i, uid)) throw Prohibido("No tiene acceso al equipo de esta iniciativa.");
        NoStore();
        return Resultado.Ok(await MiembrosJson(i));
    }

    public async Task<Resultado> Retirar(string id, string usuarioId)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        var user = ValidarId(usuarioId);
        var j = await Cuerpo();
        var e = new Dictionary<string, string>();
        var motivo = Opcional(j, "motivo", e);
        if (e.Count > 0) throw Datos("El motivo debe ser texto y es opcional.");
        await using var tx = await Escribir();
        var i = await DelPropietario(key, sesion.UsuarioId, "Solo el propietario puede retirar integrantes.");
        if (i.Propietario.PublicId == user) throw Conflicto("El propietario no puede retirarse a sí mismo.");
        if (i.Estado == "Archivada") throw Conflicto("No se puede modificar el equipo de una iniciativa archivada.");
        var m = i.Miembros.SingleOrDefault(x => x.Usuario.PublicId == user)
            ?? throw new ErrorApi(404, "NO_ENCONTRADO", "El usuario no es integrante del equipo.", new { });
        if (m.EstadoParticipacion == "Retirado") throw Conflicto("El integrante ya fue retirado.");
        m.EstadoParticipacion = "Retirado";
        m.FechaRetiro = i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        m.MotivoRetiro = motivo;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        NoStore();
        return Resultado.Ok(new { _id = m.PublicId, iniciativaId = i.PublicId, usuarioId = m.Usuario.PublicId,
            rol = m.Rol, fechaIncorporacion = m.FechaIncorporacion, estadoParticipacion = m.EstadoParticipacion,
            fechaRetiro = m.FechaRetiro, motivoRetiro = m.MotivoRetiro });
    }

    private async Task<object> ProyectoJson(Iniciativa i, Proyecto p, int? uid)
    {
        if (i.Visibilidad == "Restringida" && !Integra(i, uid)) throw Prohibido("No tiene acceso al equipo de esta iniciativa.");
        return new
        {
            _id = p.PublicId, iniciativaId = i.PublicId, propietarioId = i.Propietario.PublicId, nombre = p.Nombre,
            descripcion = p.Descripcion, objetivo = p.Objetivo, estado = p.Estado, fechaInicio = p.FechaInicio,
            fechaFinEstimada = p.FechaFinEstimada, repositorioUrl = p.RepositorioUrl, fechaCreacion = p.FechaCreacion,
            fechaUltimaModificacion = p.FechaUltimaModificacion,
            tecnologias = p.Tecnologias.OrderBy(t => t.Posicion).Select(t => t.Texto).ToArray(),
            iniciativa = new { _id = i.PublicId, titulo = i.Titulo, tipo = i.Tipo, categoria = i.Categoria, visibilidad = i.Visibilidad },
            propietario = new { _id = i.Propietario.PublicId, nombre = i.Propietario.Nombre, apellido1 = i.Propietario.Apellido1,
                apellido2 = i.Propietario.Apellido2, carrera = i.Propietario.Carrera },
            miembros = await MiembrosJson(i)
        };
    }

    private IQueryable<Iniciativa> IniciativasConProyecto() => Iniciativas().Include(i => i.Proyecto!.Tecnologias)
        .Where(i => i.Proyecto != null);

    public async Task<Resultado> VerProyecto(string id)
    {
        var uid = (await Autenticar(false))?.UsuarioId;
        var key = ValidarId(id);
        if (!await db.Proyectos.AnyAsync(p => p.PublicId == key)) throw Ausente("El proyecto no existe.", "NO_ENCONTRADO");
        var i = await Visibles(IniciativasConProyecto().AsNoTracking(), uid).SingleOrDefaultAsync(x => x.Proyecto!.PublicId == key)
            ?? throw Ausente("El proyecto no existe o no tiene acceso.", "NO_ENCONTRADO");
        NoStore();
        return Resultado.Ok(await ProyectoJson(i, i.Proyecto!, uid));
    }

    public async Task<Resultado> ListarProyectos()
    {
        var uid = (await Autenticar(false))?.UsuarioId;
        var p = Paginacion(["ambito"], ["fechaCreacion"], "-fechaCreacion");
        var ambito = Filtro("ambito") ?? "catalogo";
        if (ambito is not ("catalogo" or "propias" or "equipo")) throw Datos("El ámbito no es válido.");
        if (uid is null && ambito != "catalogo") throw SinSesion("Debe iniciar sesión para consultar ese ámbito.");
        var q = IniciativasConProyecto().AsNoTracking();
        q = ambito switch
        {
            "propias" => q.Where(i => i.Proyecto!.PropietarioId == uid),
            "equipo" => q.Where(i => i.PropietarioId == uid || i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo")),
            _ => q.Where(i => i.Visibilidad == "Pública" || (uid != null && (i.Visibilidad == "Institucional" ||
                (i.Visibilidad == "Restringida" && (i.PropietarioId == uid || i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo"))))))
        };
        var total = await q.CountAsync();
        var orden = p.Sort == "fechaCreacion" ? q.OrderBy(i => i.Proyecto!.FechaCreacion) : q.OrderByDescending(i => i.Proyecto!.FechaCreacion);
        var rows = await orden.ThenBy(i => i.Proyecto!.PublicId).Skip(p.Salto).Take(p.Size).ToListAsync();
        var items = new List<object>();
        foreach (var i in rows) items.Add(await ProyectoJson(i, i.Proyecto!, uid));
        NoStore();
        return Resultado.Ok(Pagina(items.ToArray(), total, p));
    }

    private static bool FechaCivil(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    private static bool GitHubUrl(string value) => Regex.IsMatch(value, @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
        && Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Length == 2;

    public async Task<Resultado> CrearProyecto(string id)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        var j = await Cuerpo();
        var e = new Dictionary<string, string>();
        var proyecto = new Proyecto
        {
            Nombre = Requerido(j, "nombre", e, 2), Descripcion = Requerido(j, "descripcion", e, 2),
            Objetivo = Requerido(j, "objetivo", e, 2), RepositorioUrl = Opcional(j, "repositorioUrl", e)
        };
        if (!FechaCivil(Texto(j, "fechaInicio"), out var inicio)) e["fechaInicio"] = "Indique una fecha válida YYYY-MM-DD.";
        var fin = Opcional(j, "fechaFinEstimada", e);
        if (fin is not null)
        {
            if (!FechaCivil(fin, out var fecha) || fecha < inicio) e["fechaFinEstimada"] = "La fecha final debe ser válida y no anterior a la inicial.";
            else proyecto.FechaFinEstimada = fecha;
        }
        if (proyecto.RepositorioUrl is { } url && !GitHubUrl(url)) e["repositorioUrl"] = "Indique la URL HTTPS de un repositorio de GitHub.";
        var tecnologias = Arreglo(j, "tecnologias", e);
        Revisar(e);
        proyecto.FechaInicio = inicio;
        proyecto.Tecnologias = tecnologias.Select((texto, n) => new ProyectoTecnologia { Posicion = n + 1, Texto = texto }).ToList();
        await using var tx = await Escribir();
        var i = await DelPropietario(key, sesion.UsuarioId, "Solo el propietario puede convertir la iniciativa.");
        if (i.Proyecto is not null || !EstadosActivos.Contains(i.Estado)) throw Conflicto("La iniciativa no puede convertirse en su estado actual.");
        if (Equipo(i).Count() < 2) throw Conflicto("Debe existir un integrante adicional al propietario.");
        proyecto.Iniciativa = i;
        proyecto.Propietario = i.Propietario;
        i.Estado = "Convertida en proyecto";
        i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        db.Proyectos.Add(proyecto);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Http.Response.Headers.Location = $"/api/proyectos/{proyecto.PublicId}";
        return Resultado.Json(await ProyectoJson(i, proyecto, sesion.UsuarioId), statusCode: 201);
    }
}
