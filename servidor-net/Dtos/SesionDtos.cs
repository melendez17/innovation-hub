namespace InnovationHub;

internal sealed record RegistroDto(string Nombre, string Apellido1, string? Apellido2,
    string Carrera, string Email, string Password, string Tipo);
internal sealed record CredencialesDto(string Email, string Password);
internal sealed record SesionDto(string Token, DateTimeOffset ExpiresAt, PerfilDto Usuario);
internal sealed record SesionActualDto(DateTimeOffset ExpiresAt, PerfilDto Usuario);

internal sealed record PerfilDto(string _id, string Nombre, string Apellido1, string? Apellido2,
    string Tipo, string Carrera, string? Disponibilidad, object Competencias)
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, object?> CamposOpcionales { get; init; } = new();
}
