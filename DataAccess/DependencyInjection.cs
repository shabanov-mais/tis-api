using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskApi.DataAccess.Repositories.Implementations;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        // Bağlantı sətri yalnız konfiqurasiyadan oxunur:
        // appsettings.json (lokal) və ya ConnectionStrings__Default environment dəyişəni (serverdə /etc/taskapi/secrets.env).
        // Test üçün Database=TaskApiDb_Test, prod üçün Database=TaskApiDb yazılır — kod dəyişmədən.
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Default ayarlanmayıb. appsettings.json-da və ya ConnectionStrings__Default environment dəyişənində göstərin.");

        services.AddDbContext<AppDbContext>(opt =>
        {
            // ".db" faylı (Data Source=taskapi.db) Sqlite, əks halda SQL Server mübadiləsi.
            if (connectionString.Contains(".db", StringComparison.OrdinalIgnoreCase))
                opt.UseSqlite(connectionString);
            else
                opt.UseSqlServer(connectionString);
        });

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
