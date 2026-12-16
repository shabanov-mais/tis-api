using Microsoft.Extensions.DependencyInjection;
using TaskApi.Business.Services.Implementations;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton<IPresenceService, PresenceService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRankService, RankService>();
        services.AddScoped<IInstitutionService, InstitutionService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IActivityLogService, ActivityLogService>();
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<IUserFavoriteService, UserFavoriteService>();
        services.AddScoped<IUserTaskFavoriteService, UserTaskFavoriteService>();

        return services;
    }
}
