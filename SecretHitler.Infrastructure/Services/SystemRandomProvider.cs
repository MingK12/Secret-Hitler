using System.Security.Cryptography;
using SecretHitler.Domain.Interfaces;

namespace SecretHitler.Infrastructure.Services;

public sealed class SystemRandomProvider : IRandomProvider
{
    public int NextInt(int maxExclusive) => RandomNumberGenerator.GetInt32(maxExclusive);

    public string NewId(string prefix = "") =>
        $"{prefix}{Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant()}";

    public long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
