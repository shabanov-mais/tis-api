using System.ComponentModel.DataAnnotations;

namespace TaskApi.Business.Dtos.Requests;

public class AddCommentDto
{
    [Required]
    public string Text { get; set; } = string.Empty;

    public Guid? ReplyToCommentId { get; set; }

    [MaxLength(255)]
    public string? FileName { get; set; }

    public long FileSize { get; set; }

    [MaxLength(255)]
    public string? ContentType { get; set; }

    [MaxLength(7_000_000)]
    public string? Base64Data { get; set; }
}
