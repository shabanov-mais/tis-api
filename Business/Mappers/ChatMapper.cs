namespace TaskApi.Business.Mappers;

public static class ChatMapper
{
    public static ChatMessageDto ToDto(ChatMessage message) => new()
    {
        Id = message.Id,
        SenderLogin = message.SenderLogin,
        SenderName = message.SenderName,
        ReceiverLogin = message.ReceiverLogin,
        ReceiverName = message.ReceiverName,
        Text = message.Text,
        ReplyToMessageId = message.ReplyToMessageId,
        ReplyToSenderName = message.ReplyToSenderName,
        ReplyToText = message.ReplyToText,
        CreatedAt = message.CreatedAt,
        IsRead = message.IsRead,
        IsDeleted = message.IsDeleted,
        IsEdited = message.IsEdited,
        FileName = message.FileName,
        FileType = message.FileType,
        FileBase64 = message.FileBase64
    };

    public static ChatConversationDto ToConversationDto(
        string partnerLogin,
        ChatMessage lastMessage,
        int unreadCount) => new()
    {
        PartnerLogin = partnerLogin,
        LastMessage = ToDto(lastMessage),
        UnreadCount = unreadCount
    };

    public static ChatMessage ToEntity(
        SendChatMessageDto dto,
        string senderLogin,
        string senderName,
        ChatMessage? repliedMessage) => new()
    {
        SenderLogin = senderLogin,
        SenderName = senderName,
        ReceiverLogin = dto.ReceiverLogin,
        ReceiverName = dto.ReceiverName,
        Text = dto.Text,
        ReplyToMessageId = repliedMessage?.Id,
        ReplyToSenderName = repliedMessage?.SenderName,
        ReplyToText = repliedMessage?.Text,
        FileName = dto.FileName,
        FileType = dto.FileType,
        FileBase64 = dto.FileBase64
    };

    public static void ApplyEdit(ChatMessage message, EditChatMessageDto dto)
    {
        message.Text = dto.Text;
        message.IsEdited = true;
    }
}
