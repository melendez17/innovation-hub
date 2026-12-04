using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

[Controller]
public sealed class CompetenciasController : ControllerBase
{
    private readonly Contrato servicio;

    public CompetenciasController(Contrato servicio) => this.servicio = servicio;

    [HttpGet("api/competencias")]
    public Task<IResult> Listar() => servicio.ListarCompetencias().AHttp();
}
