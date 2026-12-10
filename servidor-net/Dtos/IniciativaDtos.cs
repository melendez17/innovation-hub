using System.Text.Json.Serialization;

namespace InnovationHub;

internal record DatosIniciativa(
    string Titulo, string Tipo, string Resumen, string Descripcion,
    string? Problema, string? Beneficiados, string Categoria, string Visibilidad,
    int CantidadIntegrantes, string[] Competencias, string[] Etiquetas);

internal sealed record CrearIniciativaDto(DatosIniciativa Datos);
internal sealed record ActualizarIniciativaDto(DatosIniciativa Datos);
internal sealed record CompetenciaDto(string _id, string Nombre);
internal sealed record UsuarioBreveDto(string _id, string Nombre, string Apellido1, string? Apellido2, string Email);

internal sealed record IniciativaRestringidaDto(
    string _id, string Titulo, string Tipo, string Resumen, string Categoria,
    CompetenciaDto[] Competencias, string Visibilidad, bool AccesoCompleto);

internal sealed record IniciativaDto(
    string _id, string Titulo, string Tipo, string Resumen, string Descripcion,
    string? Problema, string? Beneficiados, string Categoria, string Visibilidad,
    int CantidadIntegrantes, string Estado, string PropietarioId, UsuarioBreveDto Propietario,
    DateTimeOffset FechaCreacion, DateTimeOffset? FechaPublicacion, DateTimeOffset FechaUltimaModificacion,
    string[] Etiquetas, UsuarioBreveDto[] Miembros, CompetenciaDto[] Competencias,
    int IntegrantesActuales, int EspaciosDisponibles,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProyectoId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? AccesoCompleto);
