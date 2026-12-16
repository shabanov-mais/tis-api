using Microsoft.AspNetCore.Identity;
using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class ChatService : IChatService
{
    private readonly IChatRepository _chatRepository;
    private readonly INotificationService _notificationService;
    private readonly IRealtimeNotifier _realtimeNotifier;
    private readonly IPresenceService _presenceService;
    private readonly UserManager<AppUser> _userManager;

    public ChatService(
        IChatRepository chatRepository,
        INotificationService notificationService,
        IRealtimeNotifier realtimeNotifier,
        IPresenceService presenceService,
        UserManager<AppUser> userManager)
    {
        _chatRepository = chatRepository;
        _notificationService = notificationService;
        _realtimeNotifier = realtimeNotifier;
        _presenceService = presenceService;
        _userManager = userManager;
    }

    public async Task<List<ChatMessageDto>> GetMessagesAsync(string login, string with)
    {
        var messages = await _chatRepository.GetConversationMessagesAsync(login, with);
        return messages.Select(ChatMapper.ToDto).ToList();
    }

    public async Task<ChatMessageDto> SendAsync(
        SendChatMessageDto dto,
        string login)
    {
        var sender = await _userManager.FindByNameAsync(login);
        var recipient = await _userManager.FindByNameAsync(dto.ReceiverLogin);
        ChatMessage? repliedMessage = null;
        if (dto.ReplyToMessageId.HasValue)
        {
            repliedMessage = await _chatRepository.GetReplyTargetAsync(
                dto.ReplyToMessageId.Value,
                login,
                dto.ReceiverLogin);
            if (repliedMessage is null)
            {
                throw new ServiceException(
                    ServiceErrorKind.BadRequest,
                    message: "Cavab verilən mesaj bu söhbətdə tapılmadı.");
            }
        }

        var message = ChatMapper.ToEntity(
            dto,
            login,
            sender?.FullName ?? login,
            repliedMessage);
        await _chatRepository.AddAsync(message);
        if (sender is not null && recipient is not null)
        {
            await _notificationService.AddAsync(
                [recipient.Id],
                sender.Id,
                NotificationType.ChatMessage,
                "Yeni mesaj",
                $"{sender.FullName} sizə mesaj göndərdi.",
                "chat",
                message.Id);
        }

        var messageDto = ChatMapper.ToDto(message);
        var recipientIds = new List<Guid>();
        if (sender is not null) recipientIds.Add(sender.Id);
        if (recipient is not null) recipientIds.Add(recipient.Id);
        await _realtimeNotifier.NotifyChatMessageChangedAsync(recipientIds, new ChatMessageChangedEventDto
        {
            Action = "created",
            Message = messageDto,
            FromLogin = login,
            ToLogin = dto.ReceiverLogin
        });

        return messageDto;
    }

    public async Task MarkReadAsync(string login, string from)
    {
        var unread = await _chatRepository.GetUnreadFromSenderAsync(login, from);
        foreach (var message in unread)
            message.IsRead = true;
        await _chatRepository.SaveChangesAsync();

        if (unread.Count > 0)
        {
            await _realtimeNotifier.NotifyChatMessageChangedAsync(
                await ResolveUserIdsAsync(login, from),
                new ChatMessageChangedEventDto
                {
                    Action = "read",
                    FromLogin = from,
                    ToLogin = login
                });
        }
    }

    public async Task DeleteAsync(Guid id, string login)
    {
        var message = await _chatRepository.GetByIdAsync(id);
        if (message is null)
            throw new ServiceException(ServiceErrorKind.NotFound);
        if (message.SenderLogin != login)
            throw new ServiceException(ServiceErrorKind.Forbidden);

        message.IsDeleted = true;
        await _chatRepository.SaveChangesAsync();

        await _realtimeNotifier.NotifyChatMessageChangedAsync(
            await ResolveUserIdsAsync(message.SenderLogin, message.ReceiverLogin),
            new ChatMessageChangedEventDto
            {
                Action = "deleted",
                Message = ChatMapper.ToDto(message),
                FromLogin = message.SenderLogin,
                ToLogin = message.ReceiverLogin
            });
    }

    public async Task EditAsync(
        Guid id,
        EditChatMessageDto dto,
        string login)
    {
        var message = await _chatRepository.GetByIdAsync(id);
        if (message is null)
            throw new ServiceException(ServiceErrorKind.NotFound);
        if (message.SenderLogin != login)
            throw new ServiceException(ServiceErrorKind.Forbidden);

        ChatMapper.ApplyEdit(message, dto);
        await _chatRepository.SaveChangesAsync();

        await _realtimeNotifier.NotifyChatMessageChangedAsync(
            await ResolveUserIdsAsync(message.SenderLogin, message.ReceiverLogin),
            new ChatMessageChangedEventDto
            {
                Action = "edited",
                Message = ChatMapper.ToDto(message),
                FromLogin = message.SenderLogin,
                ToLogin = message.ReceiverLogin
            });
    }

    public Task<int> GetUnreadCountAsync(string login, string? from) =>
        _chatRepository.GetUnreadCountAsync(login, from);

    public void Heartbeat(string login) => _presenceService.Heartbeat(login);

    public List<string> GetOnlineLogins() => _presenceService.GetOnlineLogins();

    private async Task<List<Guid>> ResolveUserIdsAsync(params string?[] logins)
    {
        var ids = new List<Guid>();
        foreach (var login in logins.Distinct())
        {
            if (string.IsNullOrWhiteSpace(login)) continue;
            var user = await _userManager.FindByNameAsync(login);
            if (user is not null)
                ids.Add(user.Id);
        }

        return ids;
    }

    public async Task<List<ChatConversationDto>> GetConversationsAsync(string login)
    {
        var messages = await _chatRepository.GetUserMessagesAsync(login);

        var partners = messages
            .Select(m => m.SenderLogin == login ? m.ReceiverLogin : m.SenderLogin)
            .Distinct()
            .ToList();

        return partners.Select(partner =>
        {
            var lastMessage = messages.First(m =>
                (m.SenderLogin == login && m.ReceiverLogin == partner) ||
                (m.SenderLogin == partner && m.ReceiverLogin == login));
            var unread = messages.Count(m =>
                m.SenderLogin == partner && m.ReceiverLogin == login && !m.IsRead);
            return ChatMapper.ToConversationDto(partner, lastMessage, unread);
        }).ToList();
    }
}
