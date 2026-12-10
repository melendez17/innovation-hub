using System.Globalization;
using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

sealed partial class Contrato
{
    private IQueryable<Solicitud> Solicitudes() => db.Solicitudes.Include(s => s.Iniciativa)
        .Include(s => s.Competencia).Include(s => s.Solicitante).ThenInclude(u => u.Competencias).AsSplitQuery();

    private static SolicitudDto SolicitudJson(Solicitud s) => new(
        s.PublicId, s.Iniciativa.PublicId, s.Solicitante.PublicId,
        new IniciativaSolicitudDto(s.Iniciativa.PublicId, s.Iniciativa.Titulo),
        new SolicitanteDto(s.Solicitante.PublicId, s.Solicitante.Nombre, s.Solicitante.Apellido1,
            s.Solicitante.Apellido2, s.Solicitante.Carrera, s.Solicitante.Tipo,
            CompetenciasJson(s.Solicitante.Competencias)),
        s.Mensaje, s.Competencia.PublicId, CompetenciaJson(s.Competencia), s.Rol, s.Disponibilidad,
        s.FechaSolicitud, s.Estado, s.FechaDecision is { } fecha
            ? new RespuestaSolicitudDto(s.Estado, s.ComentarioRespuesta, fecha) : null);

    // Con esta proyección EF arma el SELECT solo con las columnas del DTO
    private static readonly Expression<Func<Solicitud, SolicitudDto>> ProyectarSolicitud = s =>
        new SolicitudDto(s.PublicId, s.Iniciativa.PublicId, s.Solicitante.PublicId,
            new IniciativaSolicitudDto(s.Iniciativa.PublicId, s.Iniciativa.Titulo),
            new SolicitanteDto(s.Solicitante.PublicId, s.Solicitante.Nombre, s.Solicitante.Apellido1,
                s.Solicitante.Apellido2, s.Solicitante.Carrera, s.Solicitante.Tipo,
                s.Solicitante.Competencias.OrderBy(c => c.Nombre)
                    .Select(c => new CompetenciaDto(c.PublicId, c.Nombre)).ToArray()),
            s.Mensaje, s.Competencia.PublicId, new CompetenciaDto(s.Competencia.PublicId, s.Competencia.Nombre),
            s.Rol, s.Disponibilidad, s.FechaSolicitud, s.Estado,
            s.FechaDecision.HasValue ? new RespuestaSolicitudDto(s.Estado, s.ComentarioRespuesta, s.FechaDecision.Value) : null);

    private DateTimeOffset? FechaFiltro(string campo)
    {
        if (Filtro(campo) is not { } text) return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return new DateTimeOffset(day.ToDateTime(campo == "hasta" ? new TimeOnly(23, 59, 59, 999) : TimeOnly.MinValue), TimeSpan.Zero);
        if (text.Length > 10 && text[10] == 'T' && text.EndsWith('Z') &&
            DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp))
            return timestamp;
        throw Datos("Las fechas deben ser días válidos o fechas ISO en UTC.");
    }

    public async Task<Resultado> ListarSolicitudes(string? iniciativaId)
    {
        var sesion = (await Autenticar())!;
        string[] filtros = ["estado", "competenciaId", "rol", "desde", "hasta"];
        var q = db.Solicitudes.AsNoTracking();
        if (iniciativaId is not null)
        {
            var key = ValidarId(iniciativaId);
            var iniciativa = await db.Iniciativas.AsNoTracking().SingleOrDefaultAsync(i => i.PublicId == key)
                ?? throw Ausente("La iniciativa no existe.");
            if (iniciativa.PropietarioId != sesion.UsuarioId)
                throw Prohibido("Solo el propietario puede consultar las solicitudes recibidas.");
            q = q.Where(s => s.IniciativaId == iniciativa.Id);
        }
        else
        {
            filtros = [.. filtros, "iniciativaId"];
            q = q.Where(s => s.SolicitanteId == sesion.UsuarioId);
        }
        var p = Paginacion(filtros, ["fechaSolicitud"], "-fechaSolicitud");
        if (Filtro("iniciativaId") is { } init)
        {
            var id = ValidarId(init);
            q = q.Where(s => s.Iniciativa.PublicId == id);
        }
        if (FiltroOpcion("estado", EstadosSolicitud) is { } estado) q = q.Where(s => s.Estado == estado);
        if (Filtro("competenciaId") is { } comp)
        {
            var id = ValidarId(comp);
            q = q.Where(s => s.Competencia.PublicId == id);
        }
        if (Buscar("rol") is { } rol) q = q.Where(s => s.Rol == rol);
        var desde = FechaFiltro("desde");
        var hasta = FechaFiltro("hasta");
        if (desde > hasta) throw Datos("desde no puede ser posterior a hasta.");
        if (desde.HasValue) q = q.Where(s => s.FechaSolicitud >= desde);
        if (hasta.HasValue) q = q.Where(s => s.FechaSolicitud <= hasta);
        var total = await q.CountAsync();
        var orden = p.Sort == "fechaSolicitud" ? q.OrderBy(s => s.FechaSolicitud) : q.OrderByDescending(s => s.FechaSolicitud);
        var items = await orden.ThenBy(s => s.PublicId).Skip(p.Salto).Take(p.Size)
            .Select(ProyectarSolicitud).ToArrayAsync();
        NoStore();
        return Resultado.Ok(Pagina(items, total, p));
    }

    public async Task<Resultado> VerSolicitud(string id)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        var s = await Solicitudes().AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == key)
            ?? throw new ErrorApi(404, "NO_ENCONTRADA", "La solicitud no existe.", new { });
        if (s.SolicitanteId != sesion.UsuarioId && s.Iniciativa.PropietarioId != sesion.UsuarioId)
            throw Prohibido("No tiene permiso para consultar esta solicitud.");
        NoStore();
        return Resultado.Ok(SolicitudJson(s));
    }

    private static (string Competencia, string Mensaje, string Rol, string Disponibilidad)
        ValidarSolicitud(System.Text.Json.JsonElement j)
    {
        var e = new Dictionary<string, string>();
        var comp = Texto(j, "competenciaId");
        if (!IdValido(comp)) e["competenciaId"] = "Seleccione una competencia válida.";
        var mensaje = Requerido(j, "mensaje", e);
        var rol = Requerido(j, "rol", e);
        var disponibilidad = Requerido(j, "disponibilidad", e);
        if (e.ContainsKey("mensaje")) e["mensaje"] = "Escriba un mensaje de presentación.";
        if (e.ContainsKey("rol")) e["rol"] = "Indique el rol que desea desempeñar.";
        if (e.ContainsKey("disponibilidad")) e["disponibilidad"] = "Indique su disponibilidad para participar.";
        Revisar(e);
        return (comp!.ToLowerInvariant(), mensaje, rol, disponibilidad);
    }

    private async Task AplicarSolicitud(Solicitud s, string competenciaId, string mensaje,
        string rol, string disponibilidad)
    {
        s.Competencia = (await Competencias([competenciaId], "competenciaId")).Single();
        s.Mensaje = mensaje;
        s.Rol = rol;
        s.Disponibilidad = disponibilidad;
    }

    public async Task<Resultado> CrearSolicitud(string id)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        await using var tx = await Escribir();
        var i = await Visibles(Iniciativas(), sesion.UsuarioId).SingleOrDefaultAsync(x => x.PublicId == key)
            ?? throw new ErrorApi(404, "NO_ENCONTRADA", "La iniciativa no existe o no tiene acceso.", new { });
        if (i.PropietarioId == sesion.UsuarioId) throw Prohibido("No puede solicitar participar en su propia iniciativa.");
        if (!EstadosActivos.Contains(i.Estado)) throw Conflicto("La iniciativa no admite solicitudes en su estado actual.");
        if (Integra(i, sesion.UsuarioId)) throw Conflicto("Ya forma parte del equipo de esta iniciativa.");
        var u = await Usuarios().SingleAsync(x => x.Id == sesion.UsuarioId);
        var s = new Solicitud { Iniciativa = i, Solicitante = u };
        var datos = ValidarSolicitud(await Cuerpo());
        var entrada = new CrearSolicitudDto(datos.Competencia, datos.Mensaje, datos.Rol, datos.Disponibilidad);
        await AplicarSolicitud(s, entrada.CompetenciaId, entrada.Mensaje, entrada.Rol, entrada.Disponibilidad);
        db.Solicitudes.Add(s);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw Conflicto("Ya tiene una solicitud pendiente para esta iniciativa."); }
        await tx.CommitAsync();
        return Resultado.Json(new SolicitudCreadaDto(s.PublicId, i.PublicId, u.PublicId,
            s.Mensaje, s.Competencia.PublicId, s.Rol, s.Disponibilidad, s.FechaSolicitud, s.Estado), statusCode: 201);
    }

    public async Task<Resultado> CambiarSolicitud(string id, string accion)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        string? decision = null, comentario = null;
        if (accion == "resolver")
        {
            var e = new Dictionary<string, string>();
            var j = await Cuerpo();
            var entrada = new ResolverSolicitudDto(Opcion(j, "decision", e, ["Aceptada", "Rechazada"]),
                Opcional(j, "comentario", e));
            if (e.ContainsKey("decision")) e["decision"] = "Indique Aceptada o Rechazada.";
            if (e.ContainsKey("comentario")) e["comentario"] = "Escriba el comentario como texto.";
            Revisar(e);
            decision = entrada.Decision;
            comentario = entrada.Comentario;
        }
        await using var tx = await Escribir();
        var s = await Solicitudes().SingleOrDefaultAsync(x => x.PublicId == key)
            ?? throw new ErrorApi(404, "NO_ENCONTRADA", "La solicitud no existe.", new { });
        if (accion == "resolver")
        {
            if (s.Iniciativa.PropietarioId != sesion.UsuarioId) throw Prohibido("Solo el propietario puede resolver esta solicitud.");
            if (s.Estado != "Pendiente") throw Conflicto("Solo puede resolver solicitudes pendientes.");
            // Si se acepta, la persona pasa a ser miembro del equipo en la misma transacción
            if (decision == "Aceptada")
            {
                var i = await Iniciativas().SingleAsync(x => x.Id == s.IniciativaId);
                if (!EstadosActivos.Contains(i.Estado)) throw Conflicto("La iniciativa ya no admite incorporaciones.");
                if (Integra(i, s.SolicitanteId)) throw Conflicto("El solicitante ya forma parte del equipo.");
                if (Equipo(i).Count() >= i.CantidadIntegrantes) throw Conflicto("No hay espacios disponibles en el equipo.");
                if (s.Solicitante.Estado != "Activa") throw Conflicto("La cuenta del solicitante no está activa.");
                var miembro = i.Miembros.SingleOrDefault(m => m.UsuarioId == s.SolicitanteId);
                if (miembro is null)
                {
                    miembro = new Miembro { Usuario = s.Solicitante };
                    i.Miembros.Add(miembro);
                }
                miembro.Rol = s.Rol;
                miembro.FechaIncorporacion = DateTimeOffset.UtcNow;
                miembro.EstadoParticipacion = "Activo";
                miembro.FechaRetiro = null;
                miembro.MotivoRetiro = null;
                i.Estado = "En formación de equipo";
                i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
            }
            s.Estado = decision!;
            s.ComentarioRespuesta = comentario;
            s.FechaDecision = DateTimeOffset.UtcNow;
        }
        else
        {
            var verbo = accion == "editar" ? "modificar" : "cancelar";
            // Editar o cancelar solo lo puede hacer quien mandó la solicitud
            if (s.SolicitanteId != sesion.UsuarioId) throw Prohibido($"Solo el solicitante puede {verbo} esta solicitud.");
            if (s.Estado != "Pendiente") throw Conflicto($"Solo puede {verbo} solicitudes pendientes.");
            if (accion == "editar")
            {
                var datos = ValidarSolicitud(await Cuerpo());
                var entrada = new ActualizarSolicitudDto(datos.Competencia, datos.Mensaje, datos.Rol, datos.Disponibilidad);
                await AplicarSolicitud(s, entrada.CompetenciaId, entrada.Mensaje, entrada.Rol, entrada.Disponibilidad);
            }
            else s.Estado = "Cancelada";
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        NoStore();
        return Resultado.Ok(SolicitudJson(s));
    }
}
