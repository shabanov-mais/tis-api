namespace TaskApi.Business.Dtos.Responses;

public class TaskChangedEventDto
{
    public Guid TaskId { get; set; }
    public string Action { get; set; } = string.Empty;
    public Guid ActorId { get; set; }
}

public class ChatMessageChangedEventDto
{
    public string Action { get; set; } = string.Empty;
    public ChatMessageDto? Message { get; set; }
    public string FromLogin { get; set; } = string.Empty;
    public string ToLogin { get; set; } = string.Empty;
}

public class AnnouncementChangedEventDto
{
    public string Action { get; set; } = string.Empty;
    public Guid AnnouncementId { get; set; }
    public AnnouncementDto? Announcement { get; set; }
}
