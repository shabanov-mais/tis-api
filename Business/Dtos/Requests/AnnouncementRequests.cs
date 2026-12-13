using System.ComponentModel.DataAnnotations;

namespace TaskApi.Business.Dtos.Requests;

public class CreateAnnouncementDto
{
    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Text { get; set; } = string.Empty;

    public bool IsForAll { get; set; } = true;
    public List<string> RecipientLogins { get; set; } = [];
}
