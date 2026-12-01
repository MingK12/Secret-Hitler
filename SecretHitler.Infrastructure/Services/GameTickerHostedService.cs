using Microsoft.Extensions.Hosting;
using SecretHitler.Application.Services;

namespace SecretHitler.Infrastructure.Services;

public sealed class GameTickerHostedService : BackgroundService
{
    private readonly GameApplicationService _gameService;

    public GameTickerHostedService(GameApplicationService gameService)
    {
        _gameService = gameService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(400));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _gameService.ProcessPeriodicTickAsync();
            }
            catch
            {
                // Keep ticker alive on transient errors
            }
        }
    }
}
