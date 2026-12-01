using System.Collections.Concurrent;
using System.Text.Json;
using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Interfaces;

namespace SecretHitler.Infrastructure.Persistence;

public sealed class JsonFileUserRepository : IUserRepository
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    private readonly string _filePath;
    private readonly object _writeLock = new();
    private readonly ConcurrentDictionary<string, UserAccount> _byId = new();
    private readonly ConcurrentDictionary<string, UserAccount> _byUsername = new(StringComparer.OrdinalIgnoreCase);

    public JsonFileUserRepository(string? dataDirectory = null)
    {
        var dir = string.IsNullOrWhiteSpace(dataDirectory)
            ? (Environment.GetEnvironmentVariable("DATA_DIR") ?? Path.Combine(AppContext.BaseDirectory, "data"))
            : dataDirectory;

        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "users.json");
        LoadFromDisk();
    }

    public UserAccount? GetByUsername(string username)
    {
        _byUsername.TryGetValue(username.Trim(), out var user);
        return user;
    }

    public UserAccount? GetById(string userId)
    {
        _byId.TryGetValue(userId, out var user);
        return user;
    }

    public bool TryAdd(UserAccount user)
    {
        lock (_writeLock)
        {
            if (!_byUsername.TryAdd(user.Username, user))
                return false;

            _byId[user.Id] = user;
            SaveToDisk();
            return true;
        }
    }

    public int Count() => _byId.Count;

    private void LoadFromDisk()
    {
        if (!File.Exists(_filePath)) return;
        try
        {
            var json = File.ReadAllText(_filePath);
            var list = JsonSerializer.Deserialize<List<UserAccount>>(json);
            if (list is null) return;
            foreach (var u in list)
            {
                _byId[u.Id] = u;
                _byUsername[u.Username] = u;
            }
        }
        catch
        {
            // Start clean if file was corrupted
        }
    }

    private void SaveToDisk()
    {
        var snapshot = _byId.Values.OrderBy(u => u.CreatedAtMs).ToList();
        var tmpPath = $"{_filePath}.tmp";
        var json = JsonSerializer.Serialize(snapshot, JsonOpts);
        File.WriteAllText(tmpPath, json);
        File.Move(tmpPath, _filePath, overwrite: true);
    }
}
