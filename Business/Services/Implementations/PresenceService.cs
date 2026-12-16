using System.Collections.Concurrent;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

/// <summary>
/// Tək instansda işləyən presence izləyicisi. Hub connection-ları əsas
/// siqnaldır; köhnə heartbeat endpoint-i ilə uyğunluq üçün son heartbeat
/// vaxtı da saxlanılır. Singleton kimi qeydiyyatdan keçirilir.
/// </summary>
public class PresenceService : IPresenceService
{
    private readonly ConcurrentDictionary<string, int> _connections = new();
    private readonly ConcurrentDictionary<string, DateTime> _lastSeen = new();

    public void ConnectionOpened(string login)
    {
        if (string.IsNullOrWhiteSpace(login)) return;
        _connections.AddOrUpdate(login, 1, (_, count) => count + 1);
        _lastSeen[login] = DateTime.UtcNow;
    }

    public void ConnectionClosed(string login)
    {
        if (string.IsNullOrWhiteSpace(login)) return;
        if (_connections.TryGetValue(login, out var count))
        {
            if (count <= 1)
                _connections.TryRemove(login, out _);
            else
                _connections.AddOrUpdate(login, count - 1, (_, current) => Math.Max(0, current - 1));
        }
    }

    public void Heartbeat(string login)
    {
        if (string.IsNullOrWhiteSpace(login)) return;
        _lastSeen[login] = DateTime.UtcNow;
    }

    public List<string> GetOnlineLogins()
    {
        var online = new HashSet<string>(_connections.Keys);
        foreach (var (login, seenAt) in _lastSeen)
        {
            if ((DateTime.UtcNow - seenAt).TotalMinutes < 2)
                online.Add(login);
        }

        return online.OrderBy(login => login, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
