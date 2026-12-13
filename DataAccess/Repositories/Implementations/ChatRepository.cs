using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class ChatRepository : IChatRepository
{
    private readonly AppDbContext _context;

    public ChatRepository(AppDbContext context) => _context = context;

    public Task<List<ChatMessage>> GetConversationMessagesAsync(string login, string withLogin) =>
        _context.ChatMessages
            .Where(m => !m.IsDeleted &&
                ((m.SenderLogin == login && m.ReceiverLogin == withLogin) ||
                 (m.SenderLogin == withLogin && m.ReceiverLogin == login)))
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

    public Task<ChatMessage?> GetReplyTargetAsync(Guid messageId, string login, string otherLogin) =>
        _context.ChatMessages.FirstOrDefaultAsync(m =>
            m.Id == messageId &&
            !m.IsDeleted &&
            ((m.SenderLogin == login && m.ReceiverLogin == otherLogin) ||
             (m.SenderLogin == otherLogin && m.ReceiverLogin == login)));

    public async Task<ChatMessage?> GetByIdAsync(Guid id) =>
        await _context.ChatMessages.FindAsync(id);

    public Task<List<ChatMessage>> GetUnreadFromSenderAsync(string receiverLogin, string senderLogin) =>
        _context.ChatMessages
            .Where(m => m.SenderLogin == senderLogin && m.ReceiverLogin == receiverLogin && !m.IsRead)
            .ToListAsync();

    public Task<int> GetUnreadCountAsync(string receiverLogin, string? senderLogin)
    {
        var query = _context.ChatMessages
            .Where(m => m.ReceiverLogin == receiverLogin && !m.IsRead && !m.IsDeleted);
        if (!string.IsNullOrEmpty(senderLogin))
            query = query.Where(m => m.SenderLogin == senderLogin);
        return query.CountAsync();
    }

    public Task<List<ChatMessage>> GetUserMessagesAsync(string login) =>
        _context.ChatMessages
            .Where(m => !m.IsDeleted && (m.SenderLogin == login || m.ReceiverLogin == login))
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task AddAsync(ChatMessage message)
    {
        _context.ChatMessages.Add(message);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
