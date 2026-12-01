namespace SecretHitler.Application.Interfaces;

public interface IGameEventBus
{
    IDisposable Subscribe(string roomCode, Func<Task> handler);
    Task PublishRoomChangedAsync(string roomCode);
}
