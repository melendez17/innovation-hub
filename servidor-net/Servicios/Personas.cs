using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub;

sealed partial class Contrato
{
    private static readonly string[] TiposUsuario = ["Estudiante", "Docente", "Administrativo"];
    private static readonly PasswordHasher<Usuario> Passwords = new();
    // Si el correo no existe comparamos contra este hash, así no se nota cuáles correos están registrados
    private static readonly string HashFicticio = Passwords.HashPassword(new Usuario(), Guid.NewGuid().ToString());

    private static ErrorApi SinSesion(string mensaje = "Debe iniciar sesión.") => new(401, "NO_AUTENTICADO", mensaje, new { });

    // Revisamos el token Bearer; si no viene o ya venció respondemos 401
    private async Task<Sesion?> Autenticar(bool requerida = true)
    {
        if (!Http.Request.Headers.TryGetValue("Authorization", out var header))
            return requerida ? throw SinSesion() : null;
        var match = Regex.Match(header.ToString(), @"^Bearer ([A-Za-z0-9_-]{43})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) throw SinSesion();
        var hash = claveSesion.Hash(match.Groups[1].Value);
        var ahora = DateTimeOffset.UtcNow;
        var sesion = await db.Sesiones.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.TokenHash == hash && x.ExpiresAt > ahora);
        if (sesion is null || sesion.Usuario.Estado != "Activa") throw SinSesion("La sesión no está disponible. Inicie sesión otra vez.");
        return sesion;
    }

    private static PerfilDto Perfil(Usuario u, bool privado, bool expandir = true)
    {
        var campos = new Dictionary<string, object?>();
        if (expandir || u.FechaUltimaModificacion.HasValue || u.DescripcionPersonal is not null ||
            u.Portafolio is not null || u.Intereses.Count > 0)
        {
            campos["descripcionPersonal"] = u.DescripcionPersonal;
            campos["intereses"] = u.Intereses.OrderBy(i => i.Posicion).Select(i => i.Texto).ToArray();
            campos["portafolio"] = u.Portafolio;
        }
        if (privado)
        {
            campos["email"] = u.Email;
            campos["estado"] = u.Estado;
            campos["fechaRegistro"] = u.FechaRegistro;
            if (u.FechaUltimaModificacion.HasValue) campos["fechaUltimaModificacion"] = u.FechaUltimaModificacion;
        }
        object competencias = expandir ? CompetenciasJson(u.Competencias)
            : u.Competencias.Select(c => c.PublicId).ToArray();
        return new PerfilDto(u.PublicId, u.Nombre, u.Apellido1, u.Apellido2, u.Tipo, u.Carrera,
            u.Disponibilidad, competencias) { CamposOpcionales = campos };
    }

    public async Task<Resultado> IniciarSesion()
    {
        var datos = await Cuerpo();
        var email = Texto(datos, "email")?.Trim().ToLowerInvariant();
        var password = Texto(datos, "password");
        if (email is null || !EmailValido(email) || password is null || password.Length is < 1 or > 128)
            throw Datos("Envíe un correo válido y una contraseña.");
        var credenciales = new CredencialesDto(email, password);
        var u = await Usuarios().SingleOrDefaultAsync(x => x.Email == credenciales.Email);
        var coincide = Passwords.VerifyHashedPassword(u ?? new Usuario(), u?.PasswordHash ?? HashFicticio, credenciales.Password);
        if (coincide == PasswordVerificationResult.Failed || u is null || u.Estado != "Activa")
            throw new ErrorApi(401, "CREDENCIALES_INVALIDAS", "Correo o contraseña incorrectos.", new { });
        var token = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var ahora = DateTimeOffset.UtcNow;
        var expiresAt = ahora.AddHours(8);
        await db.Sesiones.Where(s => s.ExpiresAt <= ahora).ExecuteDeleteAsync();
        db.Sesiones.Add(new Sesion { Usuario = u, TokenHash = claveSesion.Hash(token), ExpiresAt = expiresAt });
        await db.SaveChangesAsync();
        NoStore();
        return Resultado.Ok(new SesionDto(token, expiresAt, Perfil(u, true, false)));
    }

    public async Task<Resultado> SesionActual(bool cerrar)
    {
        var sesion = (await Autenticar())!;
        NoStore();
        if (cerrar)
        {
            db.Sesiones.Remove(sesion);
            await db.SaveChangesAsync();
            return Resultado.NoContent();
        }
        var usuario = await Usuarios().SingleAsync(x => x.Id == sesion.UsuarioId);
        return Resultado.Ok(new SesionActualDto(sesion.ExpiresAt, Perfil(usuario, true, false)));
    }

    public async Task<Resultado> VerUsuario(string? id)
    {
        var sesion = (await Autenticar())!;
        var key = id is null ? sesion.Usuario.PublicId : ValidarId(id);
        var usuario = await Usuarios().AsNoTracking().SingleOrDefaultAsync(u => u.PublicId == key && u.Estado == "Activa")
            ?? throw new ErrorApi(404, "NO_ENCONTRADO", "El usuario no existe.", new { });
        NoStore();
        return Resultado.Ok(Perfil(usuario, id is null));
    }

    public async Task<Resultado> ListarUsuarios()
    {
        await Autenticar();
        var p = Paginacion(["q", "competenciaId", "carrera", "disponibilidad"], ["nombre", "apellido1"], "nombre");
        var q = Usuarios().AsNoTracking().Where(x => x.Estado == "Activa");
        if (Buscar("q") is { } text)
            q = q.Where(u => u.Nombre.Contains(text) || u.Apellido1.Contains(text) || (u.Apellido2 != null && u.Apellido2.Contains(text)));
        if (Filtro("competenciaId") is { } id)
        {
            var key = ValidarId(id);
            q = q.Where(x => x.Competencias.Any(c => c.PublicId == key));
        }
        if (Buscar("carrera") is { } carrera) q = q.Where(x => x.Carrera == carrera);
        if (Buscar("disponibilidad") is { } dispo) q = q.Where(x => x.Disponibilidad != null && x.Disponibilidad.Contains(dispo));
        var total = await q.CountAsync();
        var orden = p.Sort switch
        {
            "apellido1" => q.OrderBy(x => x.Apellido1),
            "-apellido1" => q.OrderByDescending(x => x.Apellido1),
            "-nombre" => q.OrderByDescending(x => x.Nombre),
            _ => q.OrderBy(x => x.Nombre)
        };
        var items = await orden.ThenBy(x => x.PublicId).Skip(p.Salto).Take(p.Size).ToListAsync();
        return Resultado.Ok(Pagina(items.Select(x => Perfil(x, false)).ToArray(), total, p));
    }

    private static bool EmailValido(string s) => s.Length <= 254 && Regex.IsMatch(s, @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
    private static bool WebUrl(string text) => Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    public async Task<Resultado> GuardarUsuario(bool nuevo)
    {
        var sesion = nuevo ? null : await Autenticar();
        var j = await Cuerpo();
        var e = new Dictionary<string, string>();
        var nombre = Requerido(j, "nombre", e, 2, 200);
        var apellido1 = Requerido(j, "apellido1", e, 2, 200);
        var apellido2 = Opcional(j, "apellido2", e);
        if (apellido2 is not null && apellido2.Length is < 2 or > 200) e["apellido2"] = "Escriba entre 2 y 200 caracteres o deje el campo vacío.";
        var carrera = Requerido(j, "carrera", e, 2, 200);
        if (nuevo)
        {
            var email = Texto(j, "email")?.Trim().ToLowerInvariant() ?? "";
            if (!EmailValido(email)) e["email"] = "Escriba un correo electrónico válido.";
            var password = Texto(j, "password") ?? "";
            if (password.Length is < 8 or > 128 || string.IsNullOrWhiteSpace(password)) e["password"] = "Use una contraseña de entre 8 y 128 caracteres.";
            if (Texto(j, "confirmacionPassword") != password) e["confirmacionPassword"] = "La confirmación debe coincidir con la contraseña.";
            var tipo = Opcion(j, "tipo", e, TiposUsuario);
            if (Campo(j, "aceptaTerminos").ValueKind != System.Text.Json.JsonValueKind.True) e["aceptaTerminos"] = "Debe aceptar los términos de utilización.";
            Revisar(e);
            var entrada = new RegistroDto(nombre, apellido1, apellido2, carrera, email, password, tipo);
            var usuario = new Usuario { Nombre = entrada.Nombre, Apellido1 = entrada.Apellido1,
                Apellido2 = entrada.Apellido2, Carrera = entrada.Carrera, Email = entrada.Email, Tipo = entrada.Tipo };
            // Nunca guardamos la contraseña, solo el hash
            usuario.PasswordHash = Passwords.HashPassword(usuario, entrada.Password);
            db.Usuarios.Add(usuario);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ErrorApi(409, "CONFLICTO", "Este correo electrónico ya está registrado.", new { email = "Utilice otro correo electrónico." });
            }
            return Resultado.Json(Perfil(usuario, true, false), statusCode: 201);
        }
        var descripcion = Opcional(j, "descripcionPersonal", e);
        var disponibilidad = Opcional(j, "disponibilidad", e);
        var portafolio = Opcional(j, "portafolio", e);
        if (portafolio is not null && !WebUrl(portafolio)) e["portafolio"] = "Escriba una dirección web válida para su portafolio.";
        var intereses = Arreglo(j, "intereses", e);
        var ids = Arreglo(j, "competencias", e, true);
        if (ids.Distinct().Count() != ids.Length) e["competencias"] = "No puede repetir competencias.";
        Revisar(e);
        var u = await Usuarios().SingleAsync(x => x.Id == sesion!.UsuarioId);
        u.Nombre = nombre; u.Apellido1 = apellido1; u.Apellido2 = apellido2; u.Carrera = carrera;
        u.DescripcionPersonal = descripcion; u.Disponibilidad = disponibilidad; u.Portafolio = portafolio;
        u.FechaUltimaModificacion = DateTimeOffset.UtcNow;
        u.Competencias = await Competencias(ids);
        ActualizarTextos(u.Intereses, intereses, x => x.Posicion, (x, t) => x.Texto = t,
            (n, t) => new UsuarioInteres { Posicion = n, Texto = t });
        await db.SaveChangesAsync();
        NoStore();
        return Resultado.Ok(Perfil(u, true));
    }

    private static void ActualizarTextos<T>(List<T> actuales, string[] nuevos, Func<T, int> posicion,
        Action<T, string> asignar, Func<int, string, T> crear)
    {
        actuales.RemoveAll(x => posicion(x) > nuevos.Length);
        var posiciones = actuales.ToDictionary(posicion);
        for (var i = 0; i < nuevos.Length; i++)
        {
            if (posiciones.TryGetValue(i + 1, out var fila)) asignar(fila, nuevos[i]);
            else actuales.Add(crear(i + 1, nuevos[i]));
        }
    }
}
