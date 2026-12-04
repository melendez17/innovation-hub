using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

static class Demo
{
    private static string Id(string coleccion, string clave) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"innovation-hub-demostracion-v1:{coleccion}:{clave}")))[..24];
    private static string? Texto(JsonElement row, string name) => row.TryGetProperty(name, out var field) ? field.GetString() : null;
    private static IEnumerable<string> Lista(JsonElement row, string name) => row.TryGetProperty(name, out var field)
        ? field.EnumerateArray().Select(x => x.GetString()!) : [];
    private static string Clave(JsonElement row) => Texto(row, "clave")!;

    public static async Task Cargar(HubDb db)
    {
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "demo.json")));
        var root = json.RootElement;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var competencias = await db.Competencias.ToDictionaryAsync(c => c.Nombre, StringComparer.OrdinalIgnoreCase);
        foreach (var nombre in Lista(root, "competencias"))
        {
            if (competencias.ContainsKey(nombre)) continue;
            var c = new Competencia { PublicId = Id("competencias", nombre), Nombre = nombre };
            competencias.Add(nombre, c);
            db.Competencias.Add(c);
        }
        var hoy = DateTimeOffset.UtcNow;
        var users = new Dictionary<string, Usuario>();
        var hasher = new PasswordHasher<Usuario>();
        var competenciasPrincipales = new Dictionary<string, Competencia>();
        foreach (var row in root.GetProperty("usuarios").EnumerateArray())
        {
            var key = Clave(row);
            var id = Id("usuarios", key);
            var email = $"{key}@demo.innovation.test";
            var u = await db.Usuarios.Include(u => u.Competencias).SingleOrDefaultAsync(u => u.PublicId == id);
            if (u is null)
            {
                if (await db.Usuarios.AnyAsync(u => u.Email == email))
                    throw new InvalidOperationException($"El correo ficticio {email} ya pertenece a otra cuenta.");
                u = new Usuario
                {
                    PublicId = id, Email = email, Nombre = Texto(row, "nombre")!, Apellido1 = Texto(row, "apellido1")!,
                    Tipo = Texto(row, "tipo")!, Carrera = Texto(row, "carrera")!, Disponibilidad = Texto(row, "disponibilidad"),
                    DescripcionPersonal = "Perfil ficticio para demostración de Innovation Hub.", FechaRegistro = hoy.AddDays(-14),
                    Intereses = Lista(row, "intereses").Select((t, n) => new UsuarioInteres { Posicion = n + 1, Texto = t }).ToList(),
                    Competencias = Lista(row, "competencias").Select(n => competencias[n]).ToList()
                };
                u.PasswordHash = hasher.HashPassword(u, "Demo2026!");
                db.Usuarios.Add(u);
            }
            users.Add(key, u);
            competenciasPrincipales.Add(key, competencias[Lista(row, "competencias").First()]);
        }
        var iniciativas = new Dictionary<string, Iniciativa>();
        foreach (var row in root.GetProperty("iniciativas").EnumerateArray())
        {
            var key = Clave(row);
            var id = Id("iniciativas", key);
            var i = await db.Iniciativas.SingleOrDefaultAsync(x => x.PublicId == id);
            if (i is null)
            {
                var propietario = users[Texto(row, "propietario")!];
                var estado = Texto(row, "estado")!;
                i = new Iniciativa
                {
                    PublicId = id, Propietario = propietario, Estado = estado, Titulo = Texto(row, "titulo")!,
                    Tipo = Texto(row, "tipo")!, Categoria = Texto(row, "categoria")!, Visibilidad = Texto(row, "visibilidad")!,
                    CantidadIntegrantes = row.GetProperty("cupo").GetInt32(), Resumen = Texto(row, "resumen")!,
                    Descripcion = Texto(row, "descripcion")!, Problema = Texto(row, "problema"),
                    Beneficiados = Texto(row, "beneficiados") ?? "Comunidad universitaria.", FechaCreacion = hoy.AddDays(-10),
                    FechaPublicacion = estado == "Borrador" ? null : hoy.AddDays(-9), FechaUltimaModificacion = hoy.AddDays(-1),
                    Competencias = Lista(row, "competencias").Select(n => competencias[n]).ToList(),
                    Etiquetas = Lista(row, "etiquetas").Select((t, n) => new IniciativaEtiqueta { Posicion = n + 1, Texto = t }).ToList()
                };
                db.Iniciativas.Add(i);
                foreach (var integrante in Lista(row, "integrantes"))
                {
                    var u = users[integrante];
                    var c = competenciasPrincipales[integrante];
                    i.Miembros.Add(new Miembro
                    {
                        PublicId = Id("miembros", $"{key}:{integrante}"), Usuario = u, Rol = c.Nombre,
                        FechaIncorporacion = hoy.AddDays(-5)
                    });
                    db.Solicitudes.Add(new Solicitud
                    {
                        PublicId = Id("solicitudes", $"aceptada:{key}:{integrante}"), Iniciativa = i, Solicitante = u,
                        Competencia = c, Mensaje = "Me gustaría aportar mis habilidades a esta iniciativa.",
                        Rol = c.Nombre, Disponibilidad = u.Disponibilidad ?? "", FechaSolicitud = hoy.AddDays(-6),
                        Estado = "Aceptada", ComentarioRespuesta = "Solicitud ficticia aceptada para demostrar el equipo.", FechaDecision = hoy.AddDays(-5)
                    });
                }
                if (estado == "Convertida en proyecto")
                    db.Proyectos.Add(new Proyecto
                    {
                        PublicId = Id("proyectos", key), Iniciativa = i, Propietario = propietario, Nombre = i.Titulo, Descripcion = i.Descripcion,
                        Objetivo = "Desarrollar una primera versión que atienda la necesidad descrita por el equipo.",
                        FechaInicio = DateOnly.FromDateTime(hoy.AddDays(-2).UtcDateTime),
                        FechaCreacion = hoy.AddDays(-2), FechaUltimaModificacion = hoy.AddDays(-2),
                        RepositorioUrl = key == "proyecto-publico" ? "https://github.com/octocat/Hello-World" : null,
                        Tecnologias = [new() { Posicion = 1, Texto = "React" }, new() { Posicion = 2, Texto = "Express" }, new() { Posicion = 3, Texto = "MongoDB" }]
                    });
            }
            iniciativas.Add(key, i);
        }
        foreach (var row in root.GetProperty("solicitudes").EnumerateArray())
        {
            var id = Id("solicitudes", Clave(row));
            if (await db.Solicitudes.AnyAsync(x => x.PublicId == id)) continue;
            var u = users[Texto(row, "solicitante")!];
            var estado = Texto(row, "estado")!;
            db.Solicitudes.Add(new Solicitud
            {
                PublicId = id, Iniciativa = iniciativas[Texto(row, "iniciativa")!], Solicitante = u,
                Competencia = competencias[Texto(row, "competencia")!], Mensaje = "Quiero colaborar y aportar al trabajo del equipo.",
                Rol = Texto(row, "rol")!, Disponibilidad = u.Disponibilidad ?? "", Estado = estado, FechaSolicitud = hoy.AddDays(-7),
                ComentarioRespuesta = estado == "Rechazada" ? "Ejemplo de una solicitud rechazada." : null,
                FechaDecision = estado == "Rechazada" ? hoy.AddDays(-6) : null
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Console.WriteLine("Datos ficticios preparados. Cuenta de demostración: ana@demo.innovation.test.");
    }
}
