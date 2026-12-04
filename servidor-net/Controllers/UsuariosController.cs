using Microsoft.AspNetCore.Mvc;

namespace InnovationHub;

[Controller]
public sealed class UsuariosController : ControllerBase
{
    private readonly Contrato servicio;

    public UsuariosController(Contrato servicio) => this.servicio = servicio;

    [HttpGet("api/usuarios")]
    public Task<IResult> Listar() => servicio.ListarUsuarios().AHttp();

    [HttpGet("api/usuarios/me")]
    public Task<IResult> ConsultarPerfil() => servicio.VerUsuario(null).AHttp();

    [HttpPut("api/usuarios/me")]
    public Task<IResult> ActualizarPerfil() => servicio.GuardarUsuario(false).AHttp();

    [HttpGet("api/usuarios/{id}")]
    public Task<IResult> Consultar(string id) => servicio.VerUsuario(id).AHttp();

    [HttpPost("api/usuarios")]
    public Task<IResult> Registrar() => servicio.GuardarUsuario(true).AHttp();
}
