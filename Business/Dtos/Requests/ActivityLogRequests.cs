using System.ComponentModel.DataAnnotations;

namespace TaskApi.Business.Dtos.Requests;

public class AddActivityLogDto
{
    [Required]
    public string Type { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}
