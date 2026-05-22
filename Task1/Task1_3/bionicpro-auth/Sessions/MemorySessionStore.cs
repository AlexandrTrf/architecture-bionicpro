using Microsoft.Extensions.Caching.Memory;

namespace Bionic.Auth.Sessions;

public class MemorySessionStore : ISessionStore
{
    private readonly IMemoryCache _cache;

    public MemorySessionStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public AuthSession? Get(string sessionId)
        => _cache.Get<AuthSession>(sessionId);

    public void Set(AuthSession session)
        => _cache.Set(
            session.SessionId,
            session,
            session.SessionExpiresAt
        );

    public void Remove(string sessionId)
        => _cache.Remove(sessionId);
}