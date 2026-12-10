namespace InnovationHub;

// Esto lo hicimos para no repetir en cada controlador cómo se pasa un Resultado a HTTP
internal static class RespuestaHttp
{
    internal static async Task<IResult> AHttp(this Task<Resultado> resultado)
    {
        var respuesta = await resultado;
        return respuesta.Estado == StatusCodes.Status204NoContent
            ? Results.NoContent()
            : Results.Json(respuesta.Datos, statusCode: respuesta.Estado);
    }
}
