using System.Collections.Concurrent;
using SecretHitler.Application.Interfaces;

namespace SecretHitler.Infrastructure.Services;

public sealed class InMemoryGameEventBus : IGameEventBus
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Func<Task>>> _subscribers =
        new(StringComparer.OrdinalIgnoreCase);

    public IDisposable Subscribe(string roomCode, Func<Task> handler)
    {
        var bucket = _subscribers.GetOrAdd(roomCode, _ => new ConcurrentDictionary<Guid, Func<Task>>());
        var id = Guid.NewGuid();
        bucket[id] = handler;
        return new Subscription(() =>
        {
            if (_subscribers.TryGetValue(roomCode, out var map))
            {
                map.TryRemove(id, out _);
            }
        });
    }

    public async Task PublishRoomChangedAsync(string roomCode)
    {
        if (!_subscribers.TryGetValue(roomCode, out var bucket)) return;

        var handlers = bucket.Values.ToList();
        foreach (var handler in handlers)
        {
            try
            {
                await handler();
            }
            catch
            {
                // Ignore disposed circuit errors
            }
        }
    }

    private sealed class Subscription(Action onDispose) : IDisposable
    {
        private int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                onDispose();
        }
    }
}
