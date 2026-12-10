using System.Security.Cryptography;
using System.Text;

namespace InnovationHub;

// En la base no guardamos el token tal cual, guardamos su HMAC con la clave de User Secrets
internal sealed class ClaveSesion(string? clave)
{
    public string Hash(string token)
    {
        if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
            throw new InvalidOperationException("Configure Sesion:Clave con al menos 32 bytes aleatorios.");
        return Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(clave), Encoding.UTF8.GetBytes(token)));
    }
}
