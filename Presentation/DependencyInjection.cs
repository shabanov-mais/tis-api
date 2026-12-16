using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Threading.RateLimiting;
using TaskApi.Business.Services.Interfaces;
using TaskApi.Presentation.Hubs;
using TaskApi.Presentation.Middleware;
using TaskApi.Presentation.Services;

namespace TaskApi.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // JWT imza açarı: repo-da SAXLANMIR — user-secrets (dev) və ya
        // Jwt__Key mühit dəyişəni (prod) ilə verilməlidir. Açar zəif/yoxdursa
        // proqram başlamır ki, təhlükəsiz olmayan default-a heç vaxt qayıtmasın.
        var jwtKey = configuration["Jwt:Key"];
        const string oldPlaceholder = "CHANGE_THIS_TO_A_LONG_RANDOM_SECRET_KEY_MIN_32_CHARS";
        if (string.IsNullOrWhiteSpace(jwtKey)
            || jwtKey == oldPlaceholder
            || Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT imza açarı (Jwt:Key) təyin olunmayıb və ya çox zəifdir (min 32 bayt). " +
                "Development üçün: dotnet user-secrets set \"Jwt:Key\" \"<güclü təsadüfi açar>\". " +
                "Production üçün: Jwt__Key mühit dəyişənini təyin edin.");
        }

        services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = 403;
                return Task.CompletedTask;
            };
        });

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(opt =>
        {
            opt.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey))
            };
            opt.Events = new JwtBearerEvents
            {
                // Brauzer WebSocket-i üçün Authorization header-i göndərmək
                // mümkün deyil; SignalR client tokeni query string-də ötürür.
                // Buna yalnız hub yolu üçün icazə verilir, adi REST endpoint-ləri
                // üçün deyil.
                OnMessageReceived = context =>
                {
                    var path = context.HttpContext.Request.Path;
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        context.Token = accessToken;
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();

        // Brute-force müdafiəsi: login endpoint-inə IP başına sürət limiti
        // (dəqiqədə 10 cəhd). Hesab kilidi ilə birlikdə işləyir.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("login", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "naməlum",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        services.AddControllers();
        services.AddSignalR();
        services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();

        var allowedOrigins = environment.IsDevelopment()
            ? new[] { "http://localhost:5173", "http://127.0.0.1:5173" }
            : (configuration["Cors:AllowedOrigins"] ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (allowedOrigins.Length == 0)
            throw new InvalidOperationException(
                "Production üçün Cors:AllowedOrigins dəyərində frontend origin-i təyin edin.");

        services.AddCors(options =>
        {
            options.AddPolicy("AllowFrontend", policy =>
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials();
            });
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        return services;
    }

    public static WebApplication UsePresentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseApiExceptionHandling();

        if (!app.Environment.IsDevelopment())
            app.UseHttpsRedirection();

        app.UseCors("AllowFrontend");

        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseAuditLogging();

        app.MapControllers();
        app.MapHub<RealtimeHub>("/hubs/realtime");

        return app;
    }
}
