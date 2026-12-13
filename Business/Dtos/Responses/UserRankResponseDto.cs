namespace TaskApi.Business.Dtos.Responses;

public class UserRankDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsMilitary { get; set; }
    public int? HierarchyOrder { get; set; }
}
