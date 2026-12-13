using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class AnnouncementService : IAnnouncementService
{
    private readonly IAnnouncementRepository _announcementRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;

    public AnnouncementService(
        IAnnouncementRepository announcementRepository,
        IUserRepository userRepository,
        INotificationService notificationService)
    {
        _announcementRepository = announcementRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
    }

    public async Task<List<AnnouncementDto>> GetMineAsync(
        Guid userId,
        string userLogin)
    {
        var current = await _userRepository.GetByIdAsync(userId);
        if (current is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);

        var announcements = await _announcementRepository.GetAllWithDetailsAsync();

        var mine = announcements.Where(a =>
            a.Recipients.Contains(userLogin) ||
            (a.IsForAll && (a.Creator?.InstitutionId == null ||
                            a.Creator?.InstitutionId == current.InstitutionId)));

        return mine.Select(AnnouncementMapper.ToDto).ToList();
    }

    public async Task<List<AnnouncementDto>> GetAllAsync(Guid userId)
    {
        var current = await _userRepository.GetByIdAsync(userId);
        if (current is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        if (!UserRoleValues.TryParse(current.Role, out var currentRole) ||
            !UserRoleValues.CanManageUsers(currentRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        var announcements = await _announcementRepository.GetAllWithDetailsAsync();

        if (currentRole != UserRole.SuperAdmin)
        {
            announcements = announcements
                .Where(a => a.Creator?.InstitutionId == current.InstitutionId)
                .ToList();
        }

        return announcements.Select(AnnouncementMapper.ToDto).ToList();
    }

    public async Task<AnnouncementDto> CreateAsync(
        CreateAnnouncementDto dto,
        Guid userId)
    {
        var current = await _userRepository.GetByIdAsync(userId);
        if (current is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        if (!UserRoleValues.TryParse(current.Role, out var currentRole) ||
            !UserRoleValues.CanManageUsers(currentRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        var announcement = AnnouncementMapper.ToEntity(dto, userId);

        List<Guid> recipientIds;
        if (!dto.IsForAll)
        {
            var recipients = dto.RecipientLogins;
            if (currentRole != UserRole.SuperAdmin)
                recipients = await _userRepository.FilterLoginsByInstitutionAsync(current.InstitutionId, recipients);

            announcement.Recipients = recipients;
            recipientIds = await _userRepository.GetIdsByLoginsAsync(recipients);
        }
        else
        {
            recipientIds = await _userRepository.GetIdsByInstitutionAsync(current.InstitutionId);
        }

        await _announcementRepository.AddAsync(announcement);
        await _notificationService.AddAsync(
            recipientIds,
            userId,
            NotificationType.Announcement,
            $"Yeni elan: {announcement.Title}",
            announcement.Text,
            "announcement",
            announcement.Id);

        return AnnouncementMapper.ToDto(announcement);
    }

    public async Task MarkReadAsync(Guid id, string userLogin)
    {
        var announcement = await _announcementRepository.GetByIdWithReadsAsync(id);
        if (announcement is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (!announcement.Reads.Any(r => r.UserLogin == userLogin))
        {
            await _announcementRepository.AddReadAsync(new AnnouncementRead
            {
                AnnouncementId = id,
                UserLogin = userLogin
            });
        }
    }

    public async Task DeleteAsync(Guid id, Guid userId)
    {
        var current = await _userRepository.GetByIdAsync(userId);
        if (current is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        if (!UserRoleValues.TryParse(current.Role, out var currentRole) ||
            !UserRoleValues.CanManageUsers(currentRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        var announcement = await _announcementRepository.GetByIdWithCreatorAsync(id);
        if (announcement is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (currentRole != UserRole.SuperAdmin &&
            announcement.Creator?.InstitutionId != current.InstitutionId)
            throw new ServiceException(ServiceErrorKind.Forbidden);

        await _announcementRepository.DeleteAsync(announcement);
    }
}
