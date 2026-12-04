namespace InnovationHub;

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
