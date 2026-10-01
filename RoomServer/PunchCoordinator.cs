using System.Net;

namespace RoomServer;

public sealed class PunchCoordinator
{
    private readonly Dictionary<string, Host> _hosts = new(StringComparer.Ordinal);
    private readonly int _capacity;
    private readonly TimeSpan _timeToLive;

    public PunchCoordinator(int capacity, TimeSpan timeToLive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeToLive, TimeSpan.Zero);

        _capacity = capacity;
        _timeToLive = timeToLive;
    }

    public int HostCount => _hosts.Count;
    public int Capacity => _capacity;
    public TimeSpan TimeToLive => _timeToLive;

    public PunchPlan Plan(
        string token,
        IPEndPoint internalEndPoint,
        IPEndPoint externalEndPoint,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(internalEndPoint);
        ArgumentNullException.ThrowIfNull(externalEndPoint);

        if (!_hosts.TryGetValue(token, out Host host) || now - host.LastSeen > _timeToLive)
        {
            // Over capacity is only a problem for a token we are not already tracking.
            if (!_hosts.ContainsKey(token) && _hosts.Count >= _capacity) return default;

            _hosts[token] = new Host(internalEndPoint, externalEndPoint, now);
            return default;
        }

        _hosts[token] = host with { LastSeen = now };

        bool hostRefreshing = host.Internal.Equals(internalEndPoint)
            && host.External.Equals(externalEndPoint);

        return hostRefreshing ? default : new PunchPlan(host.Internal, host.External);
    }

    public int Prune(DateTimeOffset now)
    {
        List<string>? stale = null;

        foreach ((string token, Host host) in _hosts)
        {
            if (now - host.LastSeen <= _timeToLive) continue;

            (stale ??= []).Add(token);
        }

        if (stale is null) return 0;

        foreach (string token in stale) _hosts.Remove(token);

        return stale.Count;
    }

    private readonly record struct Host(
        IPEndPoint Internal,
        IPEndPoint External,
        DateTimeOffset LastSeen);
}

public readonly record struct PunchPlan(IPEndPoint? HostInternal, IPEndPoint? HostExternal)
{
    public bool ShouldIntroduce => HostInternal is not null && HostExternal is not null;
}
