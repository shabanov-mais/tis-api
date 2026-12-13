namespace TaskApi.Business.Dtos.Responses;

public class NoteDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public bool IsDateEnabled { get; set; }
    public bool IsTimeEnabled { get; set; }
    public string? Date { get; set; }
    public string? Time { get; set; }
}
