namespace Bionic.Auth.Sessions;

public interface ISessionStore
{
    AuthSession? Get(string sessionId);
    void Set(AuthSession session);
    void Remove(string sessionId);
}