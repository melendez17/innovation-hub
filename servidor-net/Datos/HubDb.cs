using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

class HubDb(DbContextOptions<HubDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Competencia> Competencias => Set<Competencia>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<Iniciativa> Iniciativas => Set<Iniciativa>();
    public DbSet<Miembro> Miembros => Set<Miembro>();
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<Proyecto> Proyectos => Set<Proyecto>();
    public DbSet<UsuarioInteres> UsuarioIntereses => Set<UsuarioInteres>();
    public DbSet<IniciativaEtiqueta> IniciativaEtiquetas => Set<IniciativaEtiqueta>();
    public DbSet<ProyectoTecnologia> ProyectoTecnologias => Set<ProyectoTecnologia>();
    public DbSet<UsuarioCompetencia> UsuarioCompetencias => Set<UsuarioCompetencia>();
    public DbSet<IniciativaCompetencia> IniciativaCompetencias => Set<IniciativaCompetencia>();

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
        model.Entity<Usuario>().HasMany(x => x.Competencias).WithMany().UsingEntity<UsuarioCompetencia>(
            right => right.HasOne(x => x.Competencia).WithMany().HasForeignKey(x => x.CompetenciaId).OnDelete(DeleteBehavior.NoAction),
            left => left.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade),
            join => join.HasKey(x => new { x.CompetenciaId, x.UsuarioId }));
        // Iniciativa y Competencia es muchos a muchos, por eso la tabla intermedia IniciativaCompetencias
        model.Entity<Iniciativa>().HasMany(x => x.Competencias).WithMany().UsingEntity<IniciativaCompetencia>(
            right => right.HasOne(x => x.Competencia).WithMany().HasForeignKey(x => x.CompetenciaId).OnDelete(DeleteBehavior.NoAction),
            left => left.HasOne(x => x.Iniciativa).WithMany().HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Cascade),
            join => join.HasKey(x => new { x.CompetenciaId, x.IniciativaId }));
        model.Entity<Iniciativa>().HasOne(x => x.Propietario).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Iniciativa>().HasMany(x => x.Miembros).WithOne().HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Miembro>().HasOne(x => x.Usuario).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Miembro>().HasIndex(x => new { x.IniciativaId, x.UsuarioId }).IsUnique();
        model.Entity<Solicitud>().HasOne(x => x.Iniciativa).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Solicitud>().HasOne(x => x.Solicitante).WithMany().OnDelete(DeleteBehavior.NoAction);
        model.Entity<Solicitud>().HasOne(x => x.Competencia).WithMany().OnDelete(DeleteBehavior.NoAction);
        // Este índice evita que alguien tenga dos solicitudes pendientes en la misma iniciativa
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
