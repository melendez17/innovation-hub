using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace InnovationHub;

static class GitHub
{
    public static async Task<IResult> Consultar(string owner, string repo, IHttpClientFactory clients, HttpContext context)
    {
        if (!SegmentoValido(owner) || !SegmentoValido(repo))
            throw new ErrorApi(400, "DATOS_INVALIDOS", "Indique un repositorio válido.", new { });
        try
        {
            var client = clients.CreateClient("GitHub");
            using var response = await client.GetAsync($"repos/{owner}/{repo}", HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests)
            {
                if (response.Headers.TryGetValues("x-ratelimit-remaining", out var limite))
                    context.Response.Headers["x-ratelimit-remaining"] = limite.FirstOrDefault();
                return Results.StatusCode((int)response.StatusCode);
            }
            if (!response.IsSuccessStatusCode) return Results.StatusCode(502);
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(context.RequestAborted), cancellationToken: context.RequestAborted);
            var repoJson = json.RootElement;
            if (repoJson.ValueKind != JsonValueKind.Object || !repoJson.TryGetProperty("private", out var privado))
                return Results.StatusCode(502);
            if (privado.ValueKind != JsonValueKind.False) return Results.NotFound();
            return Results.Json(repoJson.Clone());
        }
        catch (Exception e) when (e is HttpRequestException or JsonException ||
            (e is OperationCanceledException && !context.RequestAborted.IsCancellationRequested))
        {
            return Results.StatusCode(502);
        }
    }

    private static bool SegmentoValido(string value) => value is not ("." or "..") &&
        Regex.IsMatch(value, @"^[A-Za-z0-9_.-]{1,100}$", RegexOptions.CultureInvariant);
}
