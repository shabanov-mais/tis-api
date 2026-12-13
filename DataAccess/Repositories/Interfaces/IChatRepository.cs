namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IChatRepository
{
    Task<List<ChatMessage>> GetConversationMessagesAsync(string login, string withLogin);
    Task<ChatMessage?> GetReplyTargetAsync(Guid messageId, string login, string otherLogin);
    Task<ChatMessage?> GetByIdAsync(Guid id);
    Task<List<ChatMessage>> GetUnreadFromSenderAsync(string receiverLogin, string senderLogin);
    Task<int> GetUnreadCountAsync(string receiverLogin, string? senderLogin);
    Task<List<ChatMessage>> GetUserMessagesAsync(string login);
    Task AddAsync(ChatMessage message);
    Task SaveChangesAsync();
}
