namespace TaskApi.Business.Mappers;

public static class ActivityLogMapper
{
    public static ActivityLogDto ToDto(ActivityLogItem log) => new()
    {
        Id = log.Id,
        Type = AuditEventTypeValues.ToApiValue(log.Type),
        UserFullName = log.UserFullName,
        UserLogin = log.UserLogin,
        Description = log.Description,
        CreatedAt = log.CreatedAt
    };

    public static ActivityLogItem ToEntity(
        string type,
        string userFullName,
        string userLogin,
        string description) => new()
    {
        Type = type,
        UserFullName = userFullName,
        UserLogin = userLogin,
        Description = description
    };
}
