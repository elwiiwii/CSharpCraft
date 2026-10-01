using RoomNet;

namespace RoomServer;

public sealed class RoomRegistry
{
    private readonly Dictionary<string, Entry> _rooms = new(StringComparer.Ordinal);
    private readonly int _capacity;
    private readonly TimeSpan _timeToLive;

    public RoomRegistry(int capacity, TimeSpan timeToLive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeToLive, TimeSpan.Zero);

        _capacity = capacity;
        _timeToLive = timeToLive;
    }

    public int Count => _rooms.Count;
    public int Capacity => _capacity;
    public TimeSpan TimeToLive => _timeToLive;

    public bool TryRegister(RoomAdvertisement room, DateTimeOffset now)
    {
        Prune(now);

        if (!DirectoryProtocol.IsSendable(room)) return false;
        if (!_rooms.ContainsKey(room.Token) && _rooms.Count >= _capacity) return false;

        _rooms[room.Token] = new Entry(room, now);
        return true;
    }

    public bool TryUnregister(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        return _rooms.Remove(token);
    }

    public IReadOnlyList<RoomAdvertisement> List(DateTimeOffset now)
    {
        Prune(now);

        return
        [
            .. _rooms.Values
                .OrderByDescending(entry => entry.Room.PlayerCount)
                .ThenBy(entry => entry.Room.Name, StringComparer.Ordinal)
                .Select(entry => entry.Room),
        ];
    }

    public int Prune(DateTimeOffset now)
    {
        List<string>? stale = null;

        foreach ((string token, Entry entry) in _rooms)
        {
            if (now - entry.LastSeen <= _timeToLive) continue;

            (stale ??= []).Add(token);
        }

        if (stale is null) return 0;

        foreach (string token in stale) _rooms.Remove(token);

        return stale.Count;
    }

    private readonly record struct Entry(RoomAdvertisement Room, DateTimeOffset LastSeen);
}
