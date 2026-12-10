using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

// El controlador no toca la base, solo llama al servicio y devuelve el código que corresponde
[Controller]
public sealed class IniciativasController : ControllerBase
{
    private readonly Contrato servicio;

    public IniciativasController(Contrato servicio) => this.servicio = servicio;

    [HttpGet("api/iniciativas")]
    public Task<IResult> Listar() => servicio.ListarIniciativas().AHttp();

    [HttpGet("api/iniciativas/{id}")]
    public Task<IResult> Consultar(string id) => servicio.VerIniciativa(id).AHttp();

    [HttpPost("api/iniciativas")]
    public Task<IResult> Crear() => servicio.GuardarIniciativa(null).AHttp();

    [HttpPut("api/iniciativas/{id}")]
    public Task<IResult> Actualizar(string id) => servicio.GuardarIniciativa(id).AHttp();

    [HttpPost("api/iniciativas/{id}/publicacion")]
    public Task<IResult> Publicar(string id) => servicio.Publicar(id).AHttp();

    [HttpDelete("api/iniciativas/{id}")]
    public Task<IResult> Eliminar(string id) => servicio.EliminarIniciativa(id).AHttp();

    [HttpPost("api/iniciativas/{id}/solicitudes")]
    public Task<IResult> CrearSolicitud(string id) => servicio.CrearSolicitud(id).AHttp();

    [HttpGet("api/iniciativas/{id}/solicitudes")]
    public Task<IResult> ListarSolicitudesRecibidas(string id) => servicio.ListarSolicitudes(id).AHttp();

    [HttpGet("api/iniciativas/{id}/miembros")]
    public Task<IResult> ListarMiembros(string id) => servicio.ListarMiembros(id).AHttp();

    [HttpPost("api/iniciativas/{id}/miembros/{usuarioId}/retiro")]
    public Task<IResult> RetirarMiembro(string id, string usuarioId) => servicio.Retirar(id, usuarioId).AHttp();

    [HttpPost("api/iniciativas/{id}/proyecto")]
    public Task<IResult> CrearProyecto(string id) => servicio.CrearProyecto(id).AHttp();
}
