namespace TaskApi.Business.Dtos.Responses;

public class ActivityLogDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string UserLogin { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
