using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SecretHitler.Application.DTOs;
using SecretHitler.Application.Interfaces;

namespace SecretHitler.Infrastructure.Security;

public sealed class HmacAuthTokenService : IAuthTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);
    private readonly byte[] _secretKey;

    public HmacAuthTokenService(string? dataDirectory = null, string? explicitSecret = null)
    {
        var secret = explicitSecret ?? Environment.GetEnvironmentVariable("AUTH_SECRET");
        if (!string.IsNullOrWhiteSpace(secret))
        {
            _secretKey = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
            return;
        }

        var dir = string.IsNullOrWhiteSpace(dataDirectory)
            ? (Environment.GetEnvironmentVariable("DATA_DIR") ?? Path.Combine(AppContext.BaseDirectory, "data"))
            : dataDirectory;

        Directory.CreateDirectory(dir);
        var keyPath = Path.Combine(dir, "auth.key");
        if (File.Exists(keyPath))
        {
            var raw = File.ReadAllText(keyPath).Trim();
            if (!string.IsNullOrEmpty(raw))
            {
                _secretKey = Convert.FromBase64String(raw);
                return;
            }
        }

        _secretKey = RandomNumberGenerator.GetBytes(32);
        File.WriteAllText(keyPath, Convert.ToBase64String(_secretKey));
    }

    public string CreateToken(AuthUserDto user)
    {
        var payload = new TokenPayload(
            user.Id,
            user.Username,
            DateTimeOffset.UtcNow.Add(TokenLifetime).ToUnixTimeSeconds());

        var payloadJson = JsonSerializer.SerializeToUtf8Bytes(payload);
        var payloadB64 = Base64UrlEncode(payloadJson);
        var sig = ComputeHmac(payloadB64);
        return $"{payloadB64}.{sig}";
    }

    public AuthUserDto? ValidateToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var dotIdx = token.IndexOf('.');
        if (dotIdx <= 0 || dotIdx >= token.Length - 1) return null;

        var payloadB64 = token[..dotIdx];
        var sigB64 = token[(dotIdx + 1)..];
        var expectedSig = ComputeHmac(payloadB64);

        var sigBytes = Encoding.ASCII.GetBytes(sigB64);
        var expectedBytes = Encoding.ASCII.GetBytes(expectedSig);
        if (sigBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(sigBytes, expectedBytes))
        {
            return null;
        }

        try
        {
            var payloadJson = Base64UrlDecode(payloadB64);
            var payload = JsonSerializer.Deserialize<TokenPayload>(payloadJson);
            if (payload is null || string.IsNullOrEmpty(payload.Id) || string.IsNullOrEmpty(payload.Username))
                return null;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > payload.Exp)
                return null;

            return new AuthUserDto(payload.Id, payload.Username);
        }
        catch
        {
            return null;
        }
    }

    private string ComputeHmac(string payloadB64)
    {
        using var hmac = new HMACSHA256(_secretKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadB64));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        var padded = s.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private sealed record TokenPayload(string Id, string Username, long Exp);
}
