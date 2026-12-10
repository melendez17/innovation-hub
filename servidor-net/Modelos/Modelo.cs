using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace InnovationHub;

abstract class Entidad
{
    public int Id { get; set; }
    [MaxLength(24)] public string PublicId { get; set; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12));
}

class Usuario : Entidad
{
    [MaxLength(200)] public string Nombre { get; set; } = "";
    [MaxLength(200)] public string Apellido1 { get; set; } = "";
    [MaxLength(200)] public string? Apellido2 { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(255)] public string PasswordHash { get; set; } = "";
    [MaxLength(30)] public string Tipo { get; set; } = "";
    [MaxLength(200)] public string Carrera { get; set; } = "";
    [MaxLength(20)] public string Estado { get; set; } = "Activa";
    public DateTimeOffset FechaRegistro { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FechaUltimaModificacion { get; set; }
    public string? DescripcionPersonal { get; set; }
    public string? Disponibilidad { get; set; } = "";
    public string? Portafolio { get; set; }
    public List<UsuarioInteres> Intereses { get; set; } = [];
    public List<Competencia> Competencias { get; set; } = [];
}

class Competencia : Entidad
{
    [MaxLength(200)] public string Nombre { get; set; } = "";
}

class Sesion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    [MaxLength(64)] public string TokenHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

class Iniciativa : Entidad
{
    public string Titulo { get; set; } = "";
    [MaxLength(20)] public string Tipo { get; set; } = "";
    public string Resumen { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string? Problema { get; set; }
    public string? Beneficiados { get; set; }
    [MaxLength(40)] public string Categoria { get; set; } = "";
    [MaxLength(20)] public string Visibilidad { get; set; } = "";
    [MaxLength(30)] public string Estado { get; set; } = "Borrador";
    public int CantidadIntegrantes { get; set; }
    public int PropietarioId { get; set; }
    public Usuario Propietario { get; set; } = null!;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FechaPublicacion { get; set; }
    public DateTimeOffset FechaUltimaModificacion { get; set; } = DateTimeOffset.UtcNow;
    public List<Competencia> Competencias { get; set; } = [];
    public List<IniciativaEtiqueta> Etiquetas { get; set; } = [];
    public List<Miembro> Miembros { get; set; } = [];
    public Proyecto? Proyecto { get; set; }
}

class UsuarioInteres
{
    public int UsuarioId { get; set; }
    public int Posicion { get; set; }
    public string Texto { get; set; } = "";
}
class IniciativaEtiqueta
{
    public int IniciativaId { get; set; }
    public int Posicion { get; set; }
    public string Texto { get; set; } = "";
}
class ProyectoTecnologia
{
    public int ProyectoId { get; set; }
    public int Posicion { get; set; }
    public string Texto { get; set; } = "";
}

class Miembro : Entidad
{
    public int IniciativaId { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public string? Rol { get; set; }
    public DateTimeOffset? FechaIncorporacion { get; set; }
    [MaxLength(10)] public string EstadoParticipacion { get; set; } = "Activo";
    public DateTimeOffset? FechaRetiro { get; set; }
    public string? MotivoRetiro { get; set; }
}

class Solicitud : Entidad
{
    public int IniciativaId { get; set; }
    public Iniciativa Iniciativa { get; set; } = null!;
    public int SolicitanteId { get; set; }
    public Usuario Solicitante { get; set; } = null!;
    public int CompetenciaId { get; set; }
    public Competencia Competencia { get; set; } = null!;
    public string Mensaje { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Disponibilidad { get; set; } = "";
    public DateTimeOffset FechaSolicitud { get; set; } = DateTimeOffset.UtcNow;
    [MaxLength(10)] public string Estado { get; set; } = "Pendiente";
    public string? ComentarioRespuesta { get; set; }
    public DateTimeOffset? FechaDecision { get; set; }
}

class Proyecto : Entidad
{
    public int IniciativaId { get; set; }
    public Iniciativa Iniciativa { get; set; } = null!;
    public int PropietarioId { get; set; }
    public Usuario Propietario { get; set; } = null!;
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Objetivo { get; set; } = "";
    [MaxLength(30)] public string Estado { get; set; } = "Planificación";
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFinEstimada { get; set; }
    public string? RepositorioUrl { get; set; }
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset FechaUltimaModificacion { get; set; } = DateTimeOffset.UtcNow;
    public List<ProyectoTecnologia> Tecnologias { get; set; } = [];
}

class UsuarioCompetencia
{
    public int CompetenciaId { get; set; }
    public int UsuarioId { get; set; }
    public Competencia Competencia { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}

class IniciativaCompetencia
{
    public int CompetenciaId { get; set; }
    public int IniciativaId { get; set; }
    public Competencia Competencia { get; set; } = null!;
    public Iniciativa Iniciativa { get; set; } = null!;
}
