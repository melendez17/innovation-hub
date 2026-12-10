namespace InnovationHub;

// El servicio devuelve esto y el controlador lo traduce al código de estado
public sealed record Resultado(int Estado, object? Datos)
{
    internal static Resultado Ok(object datos) => new(200, datos);
    internal static Resultado Json(object datos, int statusCode) => new(statusCode, datos);
    internal static Resultado NoContent() => new(204, null);
}
