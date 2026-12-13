namespace TaskApi.Business.Dtos.Responses;

public class AnnouncementDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsForAll { get; set; }
    public List<string> Recipients { get; set; } = [];
    public List<string> ReadByLogins { get; set; } = [];
    public string CreatorLogin { get; set; } = string.Empty;
}
