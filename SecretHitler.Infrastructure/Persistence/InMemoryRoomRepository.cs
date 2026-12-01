using System.Collections.Concurrent;
using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Interfaces;

namespace SecretHitler.Infrastructure.Persistence;

public sealed class InMemoryRoomRepository : IRoomRepository
{
    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.OrdinalIgnoreCase);

    public Room? GetByCode(string roomCode)
    {
        if (string.IsNullOrWhiteSpace(roomCode)) return null;
        _rooms.TryGetValue(roomCode.Trim(), out var room);
        return room;
    }

    public void Add(Room room) => _rooms[room.RoomCode] = room;

    public bool Remove(string roomCode) => _rooms.TryRemove(roomCode, out _);

    public IReadOnlyCollection<Room> GetAll() => _rooms.Values.ToList();

    public bool Exists(string roomCode) => _rooms.ContainsKey(roomCode);
}
