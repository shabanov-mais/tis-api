namespace TaskApi.Business.Dtos.Responses;

public class ChatMessageDto
{
    public Guid Id { get; set; }
    public string SenderLogin { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string ReceiverLogin { get; set; } = string.Empty;
    public string ReceiverName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public Guid? ReplyToMessageId { get; set; }
    public string? ReplyToSenderName { get; set; }
    public string? ReplyToText { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsEdited { get; set; }
    public string? FileName { get; set; }
    public string? FileType { get; set; }
    public string? FileBase64 { get; set; }
}

public class ChatConversationDto
{
    public string PartnerLogin { get; set; } = string.Empty;
    public ChatMessageDto LastMessage { get; set; } = new();
    public int UnreadCount { get; set; }
}
