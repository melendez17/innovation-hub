using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

sealed class ErrorApi(int estado, string codigo, string mensaje, object? detalles = null) : Exception(mensaje)
{
    public int Estado => estado;
    public string Codigo => codigo;
    public object? Detalles => detalles;
}

sealed partial class Contrato(HubDb db, IHttpContextAccessor accessor)
{
    private HttpContext Http => accessor.HttpContext!;
    private IQueryCollection Query => Http.Request.Query;
    private static readonly string[] Tipos = ["Reto", "Idea", "Necesidad"];
    private static readonly string[] Categorias = ["Tecnología", "Educación", "Sostenibilidad", "Impacto social", "Negocios y emprendimiento", "Salud y bienestar", "Cultura y creatividad", "Otro"];
    private static readonly string[] Estados = ["Borrador", "Publicada", "En formación de equipo", "Convertida en proyecto", "Archivada"];
    private static readonly string[] Visibilidades = ["Pública", "Institucional", "Restringida", "Privada"];
    private static readonly string[] EstadosSolicitud = ["Pendiente", "Aceptada", "Rechazada", "Cancelada"];

    private static ErrorApi Datos(string mensaje = "Revise los datos enviados.", object? detalles = null) => new(400, "DATOS_INVALIDOS", mensaje, detalles ?? new { });
    private static ErrorApi Ausente(string mensaje, string codigo = "NO_ENCONTRADA") => new(404, codigo, mensaje);
    private static ErrorApi Prohibido(string mensaje) => new(403, "PROHIBIDO", mensaje, new { });
    private static ErrorApi Conflicto(string mensaje) => new(409, "CONFLICTO", mensaje, new { });
    private static bool IdValido(string? id) => id is { Length: 24 } && id.All(Uri.IsHexDigit);
    private static string ValidarId(string id) => IdValido(id) ? id.ToLowerInvariant()
        : throw new ErrorApi(400, "ID_INVALIDO", "El identificador no es válido.");
    private void NoStore() => Http.Response.Headers.CacheControl = "no-store";
    private async Task<JsonElement> Cuerpo()
    {
        if (Http.Request.ContentLength == 0 || !Http.Request.HasJsonContentType()) return default;
        using var json = await JsonDocument.ParseAsync(Http.Request.Body, cancellationToken: Http.RequestAborted);
        if (json.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null))
            throw Datos(detalles: new { cuerpo = "Envíe un objeto con los datos." });
        return json.RootElement.Clone();
    }
    private static JsonElement Campo(JsonElement j, string key) =>
        j.ValueKind == JsonValueKind.Object && j.TryGetProperty(key, out var value) ? value : default;
    private static string? Texto(JsonElement j, string key) =>
        Campo(j, key) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
    private static string? Opcional(JsonElement j, string key, Dictionary<string, string> errors)
    {
        var value = Campo(j, key);
        if (value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String)
        {
            errors[key] = "Escriba un valor de texto.";
            return null;
        }
        var text = value.GetString()!.Trim();
        return text.Length == 0 ? null : text;
    }
    private static string Requerido(JsonElement j, string key, Dictionary<string, string> errors, int min = 1, int max = int.MaxValue)
    {
        var value = Texto(j, key)?.Trim() ?? "";
        if (value.Length < min || value.Length > max) errors[key] = "Escriba un valor válido.";
        return value;
    }
    private static string Opcion(JsonElement j, string key, Dictionary<string, string> errors, string[] valores)
    {
        var value = Texto(j, key) ?? "";
        if (!valores.Contains(value)) errors[key] = "Elija un valor de la lista.";
        return value;
    }
    private static string[] Arreglo(JsonElement j, string key, Dictionary<string, string> errors, bool ids = false)
    {
        var value = Campo(j, key);
        if (value.ValueKind == JsonValueKind.Undefined) return [];
        if (value.ValueKind == JsonValueKind.Array)
        {
            var items = value.EnumerateArray().ToArray();
            if (items.All(x => x.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(x.GetString()) &&
                (!ids || IdValido(x.GetString()))))
                return items.Select(x => ids ? x.GetString()!.ToLowerInvariant() : x.GetString()!.Trim()).ToArray();
        }
        errors[key] = ids ? "Seleccione competencias válidas." : "Envíe una lista de textos no vacíos.";
        return [];
    }
    private static void Revisar(Dictionary<string, string> errors)
    {
        if (errors.Count > 0) throw Datos(detalles: errors);
    }
    private string? Filtro(string key) => Query.TryGetValue(key, out var value) ? value.ToString() : null;
    private string? FiltroOpcion(string key, string[] valores)
    {
        var value = Filtro(key);
        if (value is not null && !valores.Contains(value)) throw Datos($"El valor de {key} no es válido.");
        return value;
    }
    private string? Buscar(string key)
    {
        var text = Filtro(key)?.Trim();
        if (text?.Length > 200) throw Datos("El texto de búsqueda es demasiado largo.");
        return text;
    }
    private (int Page, int Size, int Salto, string Sort) Paginacion(string[] filtros, string[] ordenes, string defecto)
    {
        foreach (var (key, value) in Query)
            if ((!filtros.Contains(key) && key is not ("page" or "size" or "sort")) || value.Count != 1 || string.IsNullOrWhiteSpace(value[0]))
                throw Datos($"El parámetro {key} no es válido.");
        var page = Filtro("page") ?? "1";
        var size = Filtro("size") ?? "12";
        if (!page.All(char.IsAsciiDigit) || !size.All(char.IsAsciiDigit) ||
            !int.TryParse(page, out var p) || !int.TryParse(size, out var s) || p < 1 || s is < 1 or > 100 || ((long)p - 1) * s > int.MaxValue)
            throw Datos("page debe ser positivo y size debe estar entre 1 y 100.");
        var sort = Filtro("sort") ?? defecto;
        if (!ordenes.Contains(sort.StartsWith('-') ? sort[1..] : sort)) throw Datos("El orden solicitado no es válido.");
        return (p, s, (p - 1) * s, sort);
    }
    private static object Pagina(object[] items, int total, (int Page, int Size, int Salto, string Sort) p) =>
        new { items, page = p.Page, size = p.Size, total, totalPages = (int)Math.Ceiling((double)total / p.Size) };
    private IQueryable<Iniciativa> Iniciativas() => db.Iniciativas.Include(x => x.Propietario)
        .Include(x => x.Competencias).Include(x => x.Etiquetas).Include(x => x.Miembros).ThenInclude(x => x.Usuario)
        .Include(x => x.Proyecto).AsSplitQuery();
    private IQueryable<Usuario> Usuarios() => db.Usuarios.Include(x => x.Intereses).Include(x => x.Competencias).AsSplitQuery();
    private IQueryable<Iniciativa> Visibles(IQueryable<Iniciativa> q, int? usuario) => usuario is int uid
        ? q.Where(x => (x.Estado != "Borrador" || x.PropietarioId == uid) &&
            (x.Visibilidad != "Privada" || x.PropietarioId == uid || x.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo")))
        : q.Where(x => x.Estado != "Borrador" && x.Visibilidad == "Pública");
    private static bool Integra(Iniciativa i, int? uid) => i.PropietarioId == uid ||
        i.Miembros.Any(m => m.UsuarioId == uid && m.EstadoParticipacion == "Activo");
    private static object CompetenciaJson(Competencia c) => new { _id = c.PublicId, nombre = c.Nombre };
    private static object[] CompetenciasJson(IEnumerable<Competencia> cs) => cs.OrderBy(x => x.Nombre, StringComparer.Create(new("es"), true))
        .Select(CompetenciaJson).ToArray();
    private static object UsuarioBreve(Usuario u) => new { _id = u.PublicId, nombre = u.Nombre, apellido1 = u.Apellido1, apellido2 = u.Apellido2, email = u.Email };
    private static IEnumerable<Usuario> Equipo(Iniciativa i) => i.Miembros.Where(m => m.EstadoParticipacion == "Activo")
        .Select(m => m.Usuario).Prepend(i.Propietario).DistinctBy(u => u.Id).OrderBy(u => u.PublicId);
    private static object IniciativaJson(Iniciativa i, int? uid)
    {
        var competencias = CompetenciasJson(i.Competencias);
        if (i.Visibilidad == "Restringida" && !Integra(i, uid))
            return new { _id = i.PublicId, titulo = i.Titulo, tipo = i.Tipo, resumen = i.Resumen, categoria = i.Categoria, competencias, visibilidad = i.Visibilidad, accesoCompleto = false };
        var miembros = Equipo(i).Select(UsuarioBreve).ToArray();
        var json = new Dictionary<string, object?>
        {
            ["_id"] = i.PublicId, ["titulo"] = i.Titulo, ["tipo"] = i.Tipo, ["resumen"] = i.Resumen,
            ["descripcion"] = i.Descripcion, ["problema"] = i.Problema, ["beneficiados"] = i.Beneficiados,
            ["categoria"] = i.Categoria, ["visibilidad"] = i.Visibilidad, ["cantidadIntegrantes"] = i.CantidadIntegrantes,
            ["estado"] = i.Estado, ["propietarioId"] = i.Propietario.PublicId, ["propietario"] = UsuarioBreve(i.Propietario),
            ["fechaCreacion"] = i.FechaCreacion, ["fechaPublicacion"] = i.FechaPublicacion,
            ["fechaUltimaModificacion"] = i.FechaUltimaModificacion, ["etiquetas"] = i.Etiquetas.OrderBy(e => e.Posicion).Select(e => e.Texto).ToArray(),
            ["miembros"] = miembros, ["competencias"] = competencias, ["integrantesActuales"] = miembros.Length,
            ["espaciosDisponibles"] = Math.Max(0, i.CantidadIntegrantes - miembros.Length)
        };
        if (i.Proyecto is not null) json["proyectoId"] = i.Proyecto.PublicId;
        if (uid.HasValue || i.Visibilidad == "Pública") json["accesoCompleto"] = true;
        return json;
    }
    public async Task<IResult> ListarCompetencias() => Results.Ok(await db.Competencias.AsNoTracking().OrderBy(x => x.Nombre)
        .Select(x => new { _id = x.PublicId, nombre = x.Nombre }).ToListAsync());
    public async Task<IResult> VerIniciativa(string id)
    {
        var uid = (await Autenticar(false))?.UsuarioId;
        var key = ValidarId(id);
        var i = await Visibles(Iniciativas().AsNoTracking(), uid).SingleOrDefaultAsync(x => x.PublicId == key)
            ?? throw Ausente("La iniciativa no existe o no tiene acceso.");
        return Results.Ok(IniciativaJson(i, uid));
    }
    private async Task<List<Competencia>> Competencias(string[] ids, string campo = "competencias")
    {
        var distinct = ids.Distinct().ToArray();
        var competencias = await db.Competencias.Where(x => distinct.Contains(x.PublicId)).ToListAsync();
        if (competencias.Count != distinct.Length) throw Datos(detalles:
            new Dictionary<string, string> { [campo] = campo == "competenciaId" ? "Esta competencia no existe." : "Una o más competencias no existen." });
        return competencias;
    }
    private Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> Escribir() =>
        db.Database.BeginTransactionAsync(IsolationLevel.Serializable, Http.RequestAborted);
}
