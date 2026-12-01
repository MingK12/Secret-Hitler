using SecretHitler.Domain.Entities;

namespace SecretHitler.Domain.Interfaces;

public interface IUserRepository
{
    UserAccount? GetByUsername(string username);
    UserAccount? GetById(string userId);
    bool TryAdd(UserAccount user);
    int Count();
}
