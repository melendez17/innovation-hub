using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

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

class HubDb(DbContextOptions<HubDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Competencia> Competencias => Set<Competencia>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<Iniciativa> Iniciativas => Set<Iniciativa>();
    public DbSet<Miembro> Miembros => Set<Miembro>();
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<Proyecto> Proyectos => Set<Proyecto>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.UseCollation("Latin1_General_100_CI_AS_SC");
        model.Entity<Usuario>().HasIndex(x => x.PublicId).IsUnique();
        model.Entity<Competencia>().HasIndex(x => x.PublicId).IsUnique();
        model.Entity<Iniciativa>().HasIndex(x => x.PublicId).IsUnique();
        model.Entity<Solicitud>().HasIndex(x => x.PublicId).IsUnique();
        model.Entity<Proyecto>().HasIndex(x => x.PublicId).IsUnique();
        model.Entity<Usuario>().HasIndex(x => x.Email).IsUnique();
        model.Entity<Competencia>().HasIndex(x => x.Nombre).IsUnique();
        model.Entity<Sesion>().HasIndex(x => x.TokenHash).IsUnique();
        model.Entity<Sesion>().HasIndex(x => x.ExpiresAt);
        model.Entity<UsuarioInteres>().ToTable("UsuarioIntereses").HasKey(x => new { x.UsuarioId, x.Posicion });
        model.Entity<IniciativaEtiqueta>().ToTable("IniciativaEtiquetas").HasKey(x => new { x.IniciativaId, x.Posicion });
        model.Entity<ProyectoTecnologia>().ToTable("ProyectoTecnologias").HasKey(x => new { x.ProyectoId, x.Posicion });
        model.Entity<Usuario>().HasMany(x => x.Competencias).WithMany().UsingEntity<Dictionary<string, object>>(
            "UsuarioCompetencias",
            right => right.HasOne<Competencia>().WithMany().HasForeignKey("CompetenciaId").OnDelete(DeleteBehavior.NoAction),
            left => left.HasOne<Usuario>().WithMany().HasForeignKey("UsuarioId").OnDelete(DeleteBehavior.Cascade));
        model.Entity<Iniciativa>().HasMany(x => x.Competencias).WithMany().UsingEntity<Dictionary<string, object>>(
            "IniciativaCompetencias",
            right => right.HasOne<Competencia>().WithMany().HasForeignKey("CompetenciaId").OnDelete(DeleteBehavior.NoAction),
            left => left.HasOne<Iniciativa>().WithMany().HasForeignKey("IniciativaId").OnDelete(DeleteBehavior.Cascade));
        model.Entity<Iniciativa>().HasOne(x => x.Propietario).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Iniciativa>().HasMany(x => x.Miembros).WithOne().HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Miembro>().HasOne(x => x.Usuario).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Miembro>().HasIndex(x => new { x.IniciativaId, x.UsuarioId }).IsUnique();
        model.Entity<Solicitud>().HasOne(x => x.Iniciativa).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Solicitud>().HasOne(x => x.Solicitante).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Solicitud>().HasOne(x => x.Competencia).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Solicitud>().HasIndex(x => new { x.IniciativaId, x.SolicitanteId }).IsUnique().HasFilter("[Estado] = N'Pendiente'");
        model.Entity<Proyecto>().HasOne(x => x.Iniciativa).WithOne(x => x.Proyecto).HasForeignKey<Proyecto>(x => x.IniciativaId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Proyecto>().HasOne(x => x.Propietario).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Proyecto>().HasOne<Iniciativa>().WithMany()
            .HasForeignKey(x => new { x.IniciativaId, x.PropietarioId })
            .HasPrincipalKey(x => new { x.Id, x.PropietarioId }).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Usuario>().ToTable(t => t.HasCheckConstraint("CK_Usuarios_Tipo",
            "[Tipo] IN (N'Estudiante', N'Docente', N'Administrativo')"));
        model.Entity<Iniciativa>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Iniciativas_Cupo", "[CantidadIntegrantes] >= 1");
            t.HasCheckConstraint("CK_Iniciativas_Tipo", "[Tipo] IN (N'Reto', N'Idea', N'Necesidad')");
            t.HasCheckConstraint("CK_Iniciativas_Visibilidad", "[Visibilidad] IN (N'Pública', N'Institucional', N'Restringida', N'Privada')");
            t.HasCheckConstraint("CK_Iniciativas_Estado",
                "[Estado] IN (N'Borrador', N'Publicada', N'En formación de equipo', N'Convertida en proyecto', N'Archivada')");
        });
        model.Entity<Miembro>().ToTable(t => t.HasCheckConstraint("CK_Miembros_Retiro",
            "([EstadoParticipacion] = N'Activo' AND [FechaRetiro] IS NULL AND [MotivoRetiro] IS NULL) OR " +
            "([EstadoParticipacion] = N'Retirado' AND [FechaRetiro] IS NOT NULL AND ([FechaIncorporacion] IS NULL OR [FechaRetiro] >= [FechaIncorporacion]))"));
        model.Entity<Solicitud>().ToTable(t => t.HasCheckConstraint("CK_Solicitudes_Decision",
            "([Estado] IN (N'Pendiente', N'Cancelada') AND [FechaDecision] IS NULL AND [ComentarioRespuesta] IS NULL) OR " +
            "([Estado] IN (N'Aceptada', N'Rechazada') AND [FechaDecision] IS NOT NULL AND [FechaDecision] >= [FechaSolicitud])"));
        model.Entity<Proyecto>().ToTable(t => t.HasCheckConstraint("CK_Proyectos_Fechas",
            "[FechaFinEstimada] IS NULL OR [FechaFinEstimada] >= [FechaInicio]"));
    }
}
