using Microsoft.Extensions.DependencyInjection;
using SecretHitler.Application.Interfaces;
using SecretHitler.Application.Services;
using SecretHitler.Domain.Interfaces;
using SecretHitler.Domain.Services;
using SecretHitler.Infrastructure.Persistence;
using SecretHitler.Infrastructure.Security;
using SecretHitler.Infrastructure.Services;

namespace SecretHitler.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSecretHitlerCore(this IServiceCollection services)
    {
        services.AddSingleton<IRandomProvider, SystemRandomProvider>();
        services.AddSingleton<IRoomRepository, InMemoryRoomRepository>();
        services.AddSingleton<IUserRepository>(_ => new JsonFileUserRepository());
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IAuthTokenService>(_ => new HmacAuthTokenService());
        services.AddSingleton<IGameEventBus, InMemoryGameEventBus>();
        services.AddSingleton<SecretHitlerEngine>();
        services.AddSingleton<AuthApplicationService>();
        services.AddSingleton<GameApplicationService>();
        services.AddHostedService<GameTickerHostedService>();
        return services;
    }
}
