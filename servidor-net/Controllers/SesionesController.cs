using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

[Controller]
public sealed class SesionesController : ControllerBase
{
    private readonly Contrato servicio;

    public SesionesController(Contrato servicio) => this.servicio = servicio;

    [HttpPost("api/sesiones")]
    public Task<IResult> Iniciar() => servicio.IniciarSesion().AHttp();

    [HttpGet("api/sesiones/actual")]
    public Task<IResult> Consultar() => servicio.SesionActual(false).AHttp();

    [HttpDelete("api/sesiones/actual")]
    public Task<IResult> Cerrar() => servicio.SesionActual(true).AHttp();
}
