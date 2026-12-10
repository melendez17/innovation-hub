using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

sealed partial class Contrato
{
    private static readonly string[] EstadosActivos = ["Publicada", "En formación de equipo"];

    public async Task<Resultado> ListarIniciativas()
    {
        var uid = (await Autenticar(false))?.UsuarioId;
        var p = Paginacion(["ambito", "tipo", "categoria", "competenciaId", "estado", "propietarioId", "visibilidad", "conEspacios", "q"], ["titulo", "fechaCreacion"], "-fechaCreacion");
        var ambito = Filtro("ambito") ?? "catalogo";
        var q = Iniciativas().AsNoTracking();
        if (ambito == "catalogo")
            q = q.Where(i => i.Estado != "Borrador" && i.Estado != "Archivada" && i.Visibilidad != "Privada" && (uid != null || i.Visibilidad == "Pública"));
        else if (ambito is "propias" or "equipo")
        {
            if (uid is null) throw SinSesion("Debe iniciar sesión para consultar ese ámbito.");
            q = ambito == "propias" ? q.Where(i => i.PropietarioId == uid) : q.Where(i => i.PropietarioId == uid ||
                (i.Estado != "Borrador" && i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo")));
        }
        else throw Datos("El ámbito no es válido.");

        if (FiltroOpcion("tipo", Tipos) is { } tipo) q = q.Where(i => i.Tipo == tipo);
        if (FiltroOpcion("categoria", Categorias) is { } categoria)
            q = q.Where(i => i.Categoria == categoria || (categoria == "Otro" && i.Categoria == "Otros"));
        if (FiltroOpcion("visibilidad", Visibilidades) is { } visibility) q = q.Where(i => i.Visibilidad == visibility);
        if (Filtro("competenciaId") is { } competencia)
        {
            var id = ValidarId(competencia);
            q = q.Where(i => i.Competencias.Any(c => c.PublicId == id));
        }
        if (Filtro("estado") is not null || Filtro("propietarioId") is not null || Filtro("conEspacios") is not null)
            q = q.Where(i => i.Visibilidad != "Restringida" || i.PropietarioId == uid ||
                i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo"));
        if (FiltroOpcion("estado", Estados) is { } estado) q = q.Where(i => i.Estado == estado);
        if (Filtro("propietarioId") is { } propietario)
        {
            var id = ValidarId(propietario);
            q = q.Where(i => i.Propietario.PublicId == id);
        }
        if (FiltroOpcion("conEspacios", ["true", "false"]) is { } conEspacios)
        {
            var disponible = conEspacios == "true";
            q = q.Where(i => (i.CantidadIntegrantes > 1 + i.Miembros.Count(m => m.EstadoParticipacion == "Activo" && m.UsuarioId != i.PropietarioId)) == disponible);
        }
        if (Buscar("q") is { } texto)
            q = q.Where(i => i.Titulo.Contains(texto) || i.Resumen.Contains(texto) ||
                ((i.Visibilidad != "Restringida" || i.PropietarioId == uid || i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo")) &&
                    i.Etiquetas.Any(t => t.Texto.Contains(texto))));
        var total = await q.CountAsync();
        var orden = p.Sort switch
        {
            "titulo" => q.OrderBy(i => i.Titulo),
            "-titulo" => q.OrderByDescending(i => i.Titulo),
            "fechaCreacion" => q.OrderBy(i => i.FechaCreacion),
            _ => q.OrderByDescending(i => i.FechaCreacion)
        };
        // El Skip y el Take van antes del ToListAsync para que SQL Server devuelva solo la página
        var items = await orden.ThenBy(i => i.PublicId).Skip(p.Salto).Take(p.Size).ToListAsync();
        return Resultado.Ok(Pagina(items.Select(i => IniciativaJson(i, uid)).ToArray(), total, p));
    }

    // Solo el dueño puede editar o borrar la iniciativa, si no es él respondemos 403
    private async Task<Iniciativa> DelPropietario(string key, int propietario, string mensaje)
    {
        var iniciativa = await Iniciativas().SingleOrDefaultAsync(i => i.PublicId == key) ?? throw Ausente("La iniciativa no existe.");
        if (iniciativa.PropietarioId != propietario) throw Prohibido(mensaje);
        return iniciativa;
    }

    private static DatosIniciativa ValidarIniciativa(JsonElement j)
    {
        var e = new Dictionary<string, string>();
        var cupo = Campo(j, "cantidadIntegrantes");
        var numero = 0;
        if (cupo.ValueKind != JsonValueKind.Number || !cupo.TryGetInt32(out numero) || numero < 1)
            e["cantidadIntegrantes"] = "Indique un número entero mayor que cero.";
        var datos = new DatosIniciativa(
            Requerido(j, "titulo", e, 2), Opcion(j, "tipo", e, Tipos), Requerido(j, "resumen", e, 2),
            Requerido(j, "descripcion", e, 2), Opcional(j, "problema", e), Opcional(j, "beneficiados", e),
            Opcion(j, "categoria", e, Categorias), Opcion(j, "visibilidad", e, Visibilidades), numero,
            Arreglo(j, "competencias", e, true), Arreglo(j, "etiquetas", e));
        Revisar(e);
        return datos;
    }

    private async Task AplicarIniciativa(Iniciativa i, DatosIniciativa datos)
    {
        if (datos.CantidadIntegrantes < Equipo(i).Count())
            throw Conflicto("La cantidad de integrantes no puede ser menor que el equipo actual.");
        i.Competencias = await Competencias(datos.Competencias);
        i.Titulo = datos.Titulo;
        i.Tipo = datos.Tipo;
        i.Resumen = datos.Resumen;
        i.Descripcion = datos.Descripcion;
        i.Problema = datos.Problema;
        i.Beneficiados = datos.Beneficiados;
        i.Categoria = datos.Categoria;
        i.Visibilidad = datos.Visibilidad;
        i.CantidadIntegrantes = datos.CantidadIntegrantes;
        i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        ActualizarTextos(i.Etiquetas, datos.Etiquetas, x => x.Posicion, (x, t) => x.Texto = t,
            (n, t) => new IniciativaEtiqueta { Posicion = n, Texto = t });
    }

    public async Task<Resultado> GuardarIniciativa(string? id)
    {
        var sesion = (await Autenticar())!;
        var key = id is null ? null : ValidarId(id);
        var j = await Cuerpo();
        await using var tx = await Escribir();
        var i = key is null ? new Iniciativa { Propietario = sesion.Usuario } :
            await DelPropietario(key, sesion.UsuarioId, "Solo el propietario puede modificar esta iniciativa.");
        if (i.Estado == "Archivada") throw Conflicto("No se puede modificar una iniciativa archivada.");
        var datos = ValidarIniciativa(j);
        if (key is null)
        {
            var entrada = new CrearIniciativaDto(datos);
            await AplicarIniciativa(i, entrada.Datos);
            db.Iniciativas.Add(i);
        }
        else
        {
            var entrada = new ActualizarIniciativaDto(datos);
            await AplicarIniciativa(i, entrada.Datos);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Resultado.Json(IniciativaCompleta(i, null), statusCode: key is null ? 201 : 200);
    }

    public async Task<Resultado> Publicar(string id)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        await using var tx = await Escribir();
        var i = await DelPropietario(key, sesion.UsuarioId, "Solo el propietario puede publicar esta iniciativa.");
        if (i.Estado != "Borrador") throw Conflicto("Solo se puede publicar una iniciativa en borrador.");
        i.Estado = "Publicada";
        i.FechaPublicacion = i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Resultado.Ok(IniciativaCompleta(i, null));
    }

    public async Task<Resultado> EliminarIniciativa(string id)
    {
        var sesion = (await Autenticar())!;
        var key = ValidarId(id);
        await using var tx = await Escribir();
        var i = await DelPropietario(key, sesion.UsuarioId, "Solo el propietario puede eliminar esta iniciativa.");
        if (i.Estado == "Archivada") throw Conflicto("La iniciativa ya está archivada.");
        var archivar = i.Miembros.Count > 0 || i.Proyecto is not null || await db.Solicitudes.AnyAsync(s => s.IniciativaId == i.Id);
        if (archivar)
        {
            i.Estado = "Archivada";
            i.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        }
        else db.Iniciativas.Remove(i);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return archivar ? Resultado.Ok(IniciativaCompleta(i, null)) : Resultado.NoContent();
    }
}
