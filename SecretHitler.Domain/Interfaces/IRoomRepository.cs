using SecretHitler.Domain.Entities;

namespace SecretHitler.Domain.Interfaces;

public interface IRoomRepository
{
    Room? GetByCode(string roomCode);
    void Add(Room room);
    bool Remove(string roomCode);
    IReadOnlyCollection<Room> GetAll();
    bool Exists(string roomCode);
}
