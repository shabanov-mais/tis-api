namespace TaskApi.Business.Dtos.Requests;

public class SaveNoteDto
{
    public string Text { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool IsDateEnabled { get; set; }
    public bool IsTimeEnabled { get; set; }
    public string? Date { get; set; }
    public string? Time { get; set; }
}
