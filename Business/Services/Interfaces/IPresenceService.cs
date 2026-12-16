namespace TaskApi.Business.Services.Interfaces;

public interface IPresenceService
{
    void ConnectionOpened(string login);
    void ConnectionClosed(string login);
    void Heartbeat(string login);
    List<string> GetOnlineLogins();
}
