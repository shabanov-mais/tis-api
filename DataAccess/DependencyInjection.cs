using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskApi.DataAccess.Repositories.Implementations;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlite("Data Source=taskapi.db"));
        // services.AddDbContext<AppDbContext>(opt =>
        //     opt.UseSqlServer(configuration.GetConnectionString("Default")));

        services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = false;

            // Parol siyasəti — mövcud avtomatik parollar (Soyad+123) bu şərtləri
            // ödəyir, ona görə cari axın sınmır.
            options.Password.RequireDigit = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = false;
            options.Password.RequiredLength = 6;

            // Brute-force müdafiəsi: 5 səhv cəhddən sonra hesab 15 dəqiqə kilidlənir
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRankRepository, UserRankRepository>();
        services.AddScoped<IInstitutionRepository, InstitutionRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        services.AddScoped<IChatRepository, ChatRepository>();
        services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddScoped<IUserFavoriteRepository, UserFavoriteRepository>();
        services.AddScoped<IUserTaskFavoriteRepository, UserTaskFavoriteRepository>();

        return services;
    }
}
