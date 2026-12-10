using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

[Controller]
public sealed class ProyectosController : ControllerBase
{
    private readonly Contrato servicio;

    public ProyectosController(Contrato servicio) => this.servicio = servicio;

    [HttpGet("api/proyectos")]
    public Task<IResult> Listar() => servicio.ListarProyectos().AHttp();

    [HttpGet("api/proyectos/{id}")]
    public Task<IResult> Consultar(string id) => servicio.VerProyecto(id).AHttp();
}
