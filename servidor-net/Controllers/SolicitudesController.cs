using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

[Controller]
public sealed class SolicitudesController : ControllerBase
{
    private readonly Contrato servicio;

    public SolicitudesController(Contrato servicio) => this.servicio = servicio;

    [HttpGet("api/solicitudes")]
    public Task<IResult> ListarPropias() => servicio.ListarSolicitudes(null).AHttp();

    [HttpGet("api/solicitudes/{id}")]
    public Task<IResult> Consultar(string id) => servicio.VerSolicitud(id).AHttp();

    [HttpPut("api/solicitudes/{id}")]
    public Task<IResult> Actualizar(string id) => servicio.CambiarSolicitud(id, "editar").AHttp();

    [HttpPost("api/solicitudes/{id}/cancelacion")]
    public Task<IResult> Cancelar(string id) => servicio.CambiarSolicitud(id, "cancelar").AHttp();

    [HttpPost("api/solicitudes/{id}/resolucion")]
    public Task<IResult> Resolver(string id) => servicio.CambiarSolicitud(id, "resolver").AHttp();
}
