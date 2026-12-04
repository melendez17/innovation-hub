namespace InnovationHub;

internal sealed record CrearSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
internal sealed record ActualizarSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
internal sealed record ResolverSolicitudDto(string Decision, string? Comentario);
internal sealed record IniciativaSolicitudDto(string _id, string Titulo);
internal sealed record SolicitanteDto(string _id, string Nombre, string Apellido1, string? Apellido2,
    string Carrera, string Tipo, CompetenciaDto[] Competencias);
internal sealed record RespuestaSolicitudDto(string Decision, string? Comentario, DateTimeOffset FechaDecision);
internal sealed record SolicitudDto(
    string _id, string IniciativaId, string SolicitanteId, IniciativaSolicitudDto Iniciativa,
    SolicitanteDto Solicitante, string Mensaje, string CompetenciaId, CompetenciaDto Competencia,
    string Rol, string Disponibilidad, DateTimeOffset FechaSolicitud, string Estado, RespuestaSolicitudDto? Respuesta);

internal sealed record SolicitudCreadaDto(
    string _id, string IniciativaId, string SolicitanteId, string Mensaje, string CompetenciaId,
    string Rol, string Disponibilidad, DateTimeOffset FechaSolicitud, string Estado);
