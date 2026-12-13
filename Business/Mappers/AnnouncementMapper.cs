namespace TaskApi.Business.Mappers;

public static class AnnouncementMapper
{
    public static AnnouncementDto ToDto(Announcement announcement) => new()
    {
        Id = announcement.Id,
        Title = announcement.Title,
        Text = announcement.Text,
        CreatedAt = announcement.CreatedAt,
        IsForAll = announcement.IsForAll,
        Recipients = announcement.Recipients,
        ReadByLogins = announcement.Reads.Select(r => r.UserLogin).ToList(),
        CreatorLogin = announcement.Creator?.UserName ?? string.Empty
    };

    public static Announcement ToEntity(CreateAnnouncementDto dto, Guid creatorId)
    {
        var announcement = new Announcement
        {
            Title = dto.Title,
            Text = dto.Text,
            CreatorId = creatorId,
            IsForAll = dto.IsForAll
        };
        if (!dto.IsForAll)
            announcement.Recipients = dto.RecipientLogins;
        return announcement;
    }
}
