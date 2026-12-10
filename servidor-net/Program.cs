using System.Text.Json;
using System.Text.Json.Serialization;
using InnovationHub;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// La cadena de conexión y la clave del token vienen de User Secrets, no están en el repo
var connection = builder.Configuration.GetConnectionString("InnovationHub") ??
    throw new InvalidOperationException("Configure ConnectionStrings:InnovationHub.");
builder.Services.AddDbContext<HubDb>(options => options.UseSqlServer(connection));
builder.Services.AddSingleton(new ClaveSesion(builder.Configuration["Sesion:Clave"]));
// Un servicio por petición, igual que el DbContext
builder.Services.AddScoped(sp => new Contrato(sp.GetRequiredService<HubDb>(),
    sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<ClaveSesion>()));
builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new FechaJson()));
builder.Services.AddHttpContextAccessor();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new FechaJson()));
// Solo dejamos entrar al cliente de React
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["ClientOrigin"] ?? "http://localhost:5173")
    .AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
// Con dotnet run -- --seed-demo cargamos los datos de prueba y salimos
if (args.Contains("--seed-demo"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await Demo.Cargar(scope.ServiceProvider.GetRequiredService<HubDb>());
    return;
}
app.UseCors();
// Aquí convertimos los errores al mismo formato { error: { codigo, mensaje } } que tenía Express
app.Use(async (context, next) =>
{
    try
    {
        await next();
        if (context.Response.StatusCode == 404 && !context.Response.HasStarted)
            await context.Response.WriteAsJsonAsync(new { error = new { codigo = "RUTA_NO_ENCONTRADA", mensaje = $"No existe {context.Request.Method} {context.Request.Path}{context.Request.QueryString}" } });
    }
    catch (ErrorApi e)
    {
        context.Response.StatusCode = e.Estado;
        var error = new Dictionary<string, object?> { ["codigo"] = e.Codigo, ["mensaje"] = e.Message };
        if (e.Detalles is not null) error["detalles"] = e.Detalles;
        await context.Response.WriteAsJsonAsync(new { error });
    }
    catch (Exception e) when (e is JsonException or BadHttpRequestException)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new { error = new { codigo = "JSON_INVALIDO", mensaje = "El cuerpo no es un JSON válido." } });
    }
    catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
    {
        context.Response.StatusCode = 409;
        await context.Response.WriteAsJsonAsync(new { error = new { codigo = "CONFLICTO", mensaje = "El registro ya existe.", detalles = new { } } });
    }
    catch (SqlException e) when (e.Number == 1205)
    {
        context.Response.StatusCode = 409;
        await context.Response.WriteAsJsonAsync(new { error = new { codigo = "CONFLICTO", mensaje = "Los datos cambiaron. Consulte su estado e intente otra vez.", detalles = new { } } });
    }
    // Cualquier otro error lo dejamos en el log, al cliente no le mandamos el detalle
    catch (Exception e) when (!context.Response.HasStarted)
    {
        app.Logger.LogError(e, "Error interno de la API");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = new { codigo = "ERROR_INTERNO", mensaje = "Ocurrió un error inesperado." } });
    }
});
app.MapControllers();
app.Run();

// Las fechas salen igual que en Express (ISO con milisegundos y Z) para que React no note la diferencia
sealed class FechaJson : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.GetDateTimeOffset();
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture));
}
