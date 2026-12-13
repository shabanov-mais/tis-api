namespace TaskApi.Business.Services.Interfaces;

public interface IChatService
{
    Task<List<ChatMessageDto>> GetMessagesAsync(string login, string with);
    Task<ChatMessageDto> SendAsync(SendChatMessageDto dto, string login);
    Task MarkReadAsync(string login, string from);
    Task DeleteAsync(Guid id, string login);
    Task EditAsync(Guid id, EditChatMessageDto dto, string login);
    Task<int> GetUnreadCountAsync(string login, string? from);
    void Heartbeat(string login);
    List<string> GetOnlineLogins();
    Task<List<ChatConversationDto>> GetConversationsAsync(string login);
}
