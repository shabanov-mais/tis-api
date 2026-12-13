namespace TaskApi.Business.Mappers;

public static class UserRankMapper
{
    public static UserRankDto ToDto(UserRank rank) => new()
    {
        Id = rank.Id,
        Name = rank.Name,
        IsMilitary = rank.IsMilitary,
        HierarchyOrder = rank.HierarchyOrder
    };
}
