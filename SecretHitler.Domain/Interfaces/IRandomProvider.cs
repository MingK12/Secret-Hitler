namespace SecretHitler.Domain.Interfaces;

public interface IRandomProvider
{
    int NextInt(int maxExclusive);
    string NewId(string prefix = "");
    long NowMs();
}
