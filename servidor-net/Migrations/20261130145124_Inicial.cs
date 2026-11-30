using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InnovationHub.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Competencias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competencias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellido1 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellido2 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Carrera = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DescripcionPersonal = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Disponibilidad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Portafolio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.CheckConstraint("CK_Usuarios_Tipo", "[Tipo] IN (N'Estudiante', N'Docente', N'Administrativo')");
                });

            migrationBuilder.CreateTable(
                name: "Iniciativas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Titulo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Resumen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Problema = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Beneficiados = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Categoria = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Visibilidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CantidadIntegrantes = table.Column<int>(type: "int", nullable: false),
                    PropietarioId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaPublicacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaUltimaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Iniciativas", x => x.Id);
                    table.UniqueConstraint("AK_Iniciativas_Id_PropietarioId", x => new { x.Id, x.PropietarioId });
                    table.CheckConstraint("CK_Iniciativas_Cupo", "[CantidadIntegrantes] >= 1");
                    table.CheckConstraint("CK_Iniciativas_Estado", "[Estado] IN (N'Borrador', N'Publicada', N'En formación de equipo', N'Convertida en proyecto', N'Archivada')");
                    table.CheckConstraint("CK_Iniciativas_Tipo", "[Tipo] IN (N'Reto', N'Idea', N'Necesidad')");
                    table.CheckConstraint("CK_Iniciativas_Visibilidad", "[Visibilidad] IN (N'Pública', N'Institucional', N'Restringida', N'Privada')");
                    table.ForeignKey(
                        name: "FK_Iniciativas_Usuarios_PropietarioId",
                        column: x => x.PropietarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Sesiones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sesiones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sesiones_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioCompetencias",
                columns: table => new
                {
                    CompetenciaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioCompetencias", x => new { x.CompetenciaId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_UsuarioCompetencias_Competencias_CompetenciaId",
                        column: x => x.CompetenciaId,
                        principalTable: "Competencias",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UsuarioCompetencias_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioIntereses",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Posicion = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioIntereses", x => new { x.UsuarioId, x.Posicion });
                    table.ForeignKey(
                        name: "FK_UsuarioIntereses_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IniciativaCompetencias",
                columns: table => new
                {
                    CompetenciaId = table.Column<int>(type: "int", nullable: false),
                    IniciativaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IniciativaCompetencias", x => new { x.CompetenciaId, x.IniciativaId });
                    table.ForeignKey(
                        name: "FK_IniciativaCompetencias_Competencias_CompetenciaId",
                        column: x => x.CompetenciaId,
                        principalTable: "Competencias",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IniciativaCompetencias_Iniciativas_IniciativaId",
                        column: x => x.IniciativaId,
                        principalTable: "Iniciativas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IniciativaEtiquetas",
                columns: table => new
                {
                    IniciativaId = table.Column<int>(type: "int", nullable: false),
                    Posicion = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IniciativaEtiquetas", x => new { x.IniciativaId, x.Posicion });
                    table.ForeignKey(
                        name: "FK_IniciativaEtiquetas_Iniciativas_IniciativaId",
                        column: x => x.IniciativaId,
                        principalTable: "Iniciativas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Miembros",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IniciativaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaIncorporacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EstadoParticipacion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FechaRetiro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MotivoRetiro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Miembros", x => x.Id);
                    table.CheckConstraint("CK_Miembros_Retiro", "([EstadoParticipacion] = N'Activo' AND [FechaRetiro] IS NULL AND [MotivoRetiro] IS NULL) OR ([EstadoParticipacion] = N'Retirado' AND [FechaRetiro] IS NOT NULL AND ([FechaIncorporacion] IS NULL OR [FechaRetiro] >= [FechaIncorporacion]))");
                    table.ForeignKey(
                        name: "FK_Miembros_Iniciativas_IniciativaId",
                        column: x => x.IniciativaId,
                        principalTable: "Iniciativas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Miembros_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Proyectos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IniciativaId = table.Column<int>(type: "int", nullable: false),
                    PropietarioId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Objetivo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFinEstimada = table.Column<DateOnly>(type: "date", nullable: true),
                    RepositorioUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proyectos", x => x.Id);
                    table.CheckConstraint("CK_Proyectos_Fechas", "[FechaFinEstimada] IS NULL OR [FechaFinEstimada] >= [FechaInicio]");
                    table.ForeignKey(
                        name: "FK_Proyectos_Iniciativas_IniciativaId",
                        column: x => x.IniciativaId,
                        principalTable: "Iniciativas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Proyectos_Iniciativas_IniciativaId_PropietarioId",
                        columns: x => new { x.IniciativaId, x.PropietarioId },
                        principalTable: "Iniciativas",
                        principalColumns: new[] { "Id", "PropietarioId" });
                    table.ForeignKey(
                        name: "FK_Proyectos_Usuarios_PropietarioId",
                        column: x => x.PropietarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Solicitudes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IniciativaId = table.Column<int>(type: "int", nullable: false),
                    SolicitanteId = table.Column<int>(type: "int", nullable: false),
                    CompetenciaId = table.Column<int>(type: "int", nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Disponibilidad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaSolicitud = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ComentarioRespuesta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaDecision = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublicId = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Solicitudes", x => x.Id);
                    table.CheckConstraint("CK_Solicitudes_Decision", "([Estado] IN (N'Pendiente', N'Cancelada') AND [FechaDecision] IS NULL AND [ComentarioRespuesta] IS NULL) OR ([Estado] IN (N'Aceptada', N'Rechazada') AND [FechaDecision] IS NOT NULL AND [FechaDecision] >= [FechaSolicitud])");
                    table.ForeignKey(
                        name: "FK_Solicitudes_Competencias_CompetenciaId",
                        column: x => x.CompetenciaId,
                        principalTable: "Competencias",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Solicitudes_Iniciativas_IniciativaId",
                        column: x => x.IniciativaId,
                        principalTable: "Iniciativas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Solicitudes_Usuarios_SolicitanteId",
                        column: x => x.SolicitanteId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProyectoTecnologias",
                columns: table => new
                {
                    ProyectoId = table.Column<int>(type: "int", nullable: false),
                    Posicion = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProyectoTecnologias", x => new { x.ProyectoId, x.Posicion });
                    table.ForeignKey(
                        name: "FK_ProyectoTecnologias_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Competencias_Nombre",
                table: "Competencias",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Competencias_PublicId",
                table: "Competencias",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IniciativaCompetencias_IniciativaId",
                table: "IniciativaCompetencias",
                column: "IniciativaId");

            migrationBuilder.CreateIndex(
                name: "IX_Iniciativas_PropietarioId",
                table: "Iniciativas",
                column: "PropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Iniciativas_PublicId",
                table: "Iniciativas",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Miembros_IniciativaId_UsuarioId",
                table: "Miembros",
                columns: new[] { "IniciativaId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Miembros_UsuarioId",
                table: "Miembros",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Proyectos_IniciativaId",
                table: "Proyectos",
                column: "IniciativaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proyectos_IniciativaId_PropietarioId",
                table: "Proyectos",
                columns: new[] { "IniciativaId", "PropietarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_Proyectos_PropietarioId",
                table: "Proyectos",
                column: "PropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Proyectos_PublicId",
                table: "Proyectos",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sesiones_ExpiresAt",
                table: "Sesiones",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_Sesiones_TokenHash",
                table: "Sesiones",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sesiones_UsuarioId",
                table: "Sesiones",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_CompetenciaId",
                table: "Solicitudes",
                column: "CompetenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_IniciativaId_SolicitanteId",
                table: "Solicitudes",
                columns: new[] { "IniciativaId", "SolicitanteId" },
                unique: true,
                filter: "[Estado] = N'Pendiente'");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_PublicId",
                table: "Solicitudes",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_SolicitanteId",
                table: "Solicitudes",
                column: "SolicitanteId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioCompetencias_UsuarioId",
                table: "UsuarioCompetencias",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_PublicId",
                table: "Usuarios",
                column: "PublicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IniciativaCompetencias");

            migrationBuilder.DropTable(
                name: "IniciativaEtiquetas");

            migrationBuilder.DropTable(
                name: "Miembros");

            migrationBuilder.DropTable(
                name: "ProyectoTecnologias");

            migrationBuilder.DropTable(
                name: "Sesiones");

            migrationBuilder.DropTable(
                name: "Solicitudes");

            migrationBuilder.DropTable(
                name: "UsuarioCompetencias");

            migrationBuilder.DropTable(
                name: "UsuarioIntereses");

            migrationBuilder.DropTable(
                name: "Proyectos");

            migrationBuilder.DropTable(
                name: "Competencias");

            migrationBuilder.DropTable(
                name: "Iniciativas");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
