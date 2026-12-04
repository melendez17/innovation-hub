namespace InnovationHub;

internal sealed record RegistroDto(string Nombre, string Apellido1, string? Apellido2,
    string Carrera, string Email, string Password, string Tipo);
internal sealed record CredencialesDto(string Email, string Password);
internal sealed record SesionDto(string Token, DateTimeOffset ExpiresAt, object Usuario);
internal sealed record SesionActualDto(DateTimeOffset ExpiresAt, object Usuario);
