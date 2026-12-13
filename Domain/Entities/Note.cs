namespace TaskApi.Domain.Entities;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserLogin { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public bool IsCompleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDateEnabled { get; set; } = false;

    public bool IsTimeEnabled { get; set; } = false;

    public string? Date { get; set; }

    public string? Time { get; set; }
}
