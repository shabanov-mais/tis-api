using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Middleware;

public static class AuditLoggingMiddleware
{
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder app)
    {
        // AUDIT: hər vəziyyət-dəyişən sorğu serverdə avtomatik qeydə alınır.
        // Client-dən asılı deyil — birbaşa API-yə edilən əməliyyatlar da loglanır,
        // saxtalaşdırıla və ya silinə bilməz.
        return app.Use(async (ctx, next) =>
        {
            await next();
            try
            {
                var m = ctx.Request.Method;
                if (m != "POST" && m != "PUT" && m != "PATCH" && m != "DELETE") return;

                var path = ctx.Request.Path.Value ?? "";
                if (!path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)) return;

                // Audit endpoint-inin özü, giriş (ayrıca loglanır) və gürültülü
                // (heartbeat / oxundu-işarəsi) sorğular xaric
                if (path.Contains("/activitylog", StringComparison.OrdinalIgnoreCase)) return;
                if (path.Contains("/auth/login", StringComparison.OrdinalIgnoreCase)) return;
                if (path.Contains("/heartbeat", StringComparison.OrdinalIgnoreCase)) return;
                if (path.Contains("/read", StringComparison.OrdinalIgnoreCase)) return;

                var status = ctx.Response.StatusCode;
                if (status < 200 || status >= 300) return;

                var u = ctx.User;
                if (u?.Identity?.IsAuthenticated != true) return;

                var (tip, desc) = AuditMap(m, path);

                var activityLogService = ctx.RequestServices.GetRequiredService<IActivityLogService>();
                await activityLogService.AddAsync(
                    tip,
                    u.FindFirst("fullName")?.Value ?? u.Identity!.Name ?? "",
                    u.FindFirst(ClaimTypes.Name)?.Value ?? "",
                    desc);
            }
            catch { /* audit uğursuzluğu əsas sorğunu pozmamalıdır */ }
        });
    }

    // Sorğu yolu → (tip, oxunaqlı təsvir). Tanınmayanlar üçün ümumi geriyə-dönüş.
    private static (string tip, string desc) AuditMap(string method, string path)
    {
        var p = path.ToLowerInvariant();
        bool POST = method == "POST", PUT = method == "PUT", DEL = method == "DELETE", PATCH = method == "PATCH";

        if (p.StartsWith("/api/auth/register")) return (AuditEventType.UserCreated.ToStorageValue(), "istifadəçi yaratdı");
        if (p.StartsWith("/api/auth/change-credentials")) return (AuditEventType.CredentialsChanged.ToStorageValue(), "giriş məlumatını dəyişdi");

        if (p.StartsWith("/api/users") && PUT) return (AuditEventType.UserUpdated.ToStorageValue(), "istifadəçi məlumatını dəyişdi");
        if (p.StartsWith("/api/users") && DEL) return (AuditEventType.UserDeleted.ToStorageValue(), "istifadəçi sildi");

        if (p.StartsWith("/api/tasks"))
        {
            if (p.Contains("/complete")) return (AuditEventType.TaskCompleted.ToStorageValue(), "tapşırığı tamamladı");
            if (p.Contains("/status")) return (AuditEventType.TaskStatusChanged.ToStorageValue(), "tapşırıq statusunu dəyişdi");
            if (p.Contains("/comments")) return (AuditEventType.TaskCommented.ToStorageValue(), "tapşırığa şərh yazdı");
            if (p.Contains("/subtasks")) return (AuditEventType.SubtaskChanged.ToStorageValue(), "alt tapşırıq dəyişdi");
            if (POST) return (AuditEventType.TaskCreated.ToStorageValue(), "tapşırıq yaratdı");
            if (PUT) return (AuditEventType.TaskUpdated.ToStorageValue(), "tapşırığı redaktə etdi");
            if (DEL) return (AuditEventType.TaskDeleted.ToStorageValue(), "tapşırıq sildi");
        }

        if (p.StartsWith("/api/announcements") && POST) return (AuditEventType.AnnouncementSent.ToStorageValue(), "elan göndərdi");
        if (p.StartsWith("/api/announcements") && DEL) return (AuditEventType.AnnouncementDeleted.ToStorageValue(), "elan sildi");

        if (p.StartsWith("/api/institutions") && POST) return (AuditEventType.InstitutionCreated.ToStorageValue(), "müəssisə yaratdı");
        if (p.StartsWith("/api/institutions") && PUT) return (AuditEventType.InstitutionUpdated.ToStorageValue(), "müəssisəni dəyişdi");
        if (p.StartsWith("/api/institutions") && DEL) return (AuditEventType.InstitutionDeleted.ToStorageValue(), "müəssisə sildi");

        if (p.StartsWith("/api/departments") && POST) return (AuditEventType.DepartmentCreated.ToStorageValue(), "bölmə yaratdı");
        if (p.StartsWith("/api/departments") && PUT) return (AuditEventType.DepartmentUpdated.ToStorageValue(), "bölməni dəyişdi");
        if (p.StartsWith("/api/departments") && DEL) return (AuditEventType.DepartmentDeleted.ToStorageValue(), "bölmə sildi");

        if (p.StartsWith("/api/chat/messages") && POST) return (AuditEventType.ChatMessageSent.ToStorageValue(), "mesaj göndərdi");
        if (p.StartsWith("/api/chat/messages") && PATCH) return (AuditEventType.ChatMessageUpdated.ToStorageValue(), "mesajı redaktə etdi");
        if (p.StartsWith("/api/chat/messages") && DEL) return (AuditEventType.ChatMessageDeleted.ToStorageValue(), "mesajı sildi");

        if (p.StartsWith("/api/notes") && POST) return (AuditEventType.NoteCreated.ToStorageValue(), "qeyd yaratdı");
        if (p.StartsWith("/api/notes") && PUT) return (AuditEventType.NoteUpdated.ToStorageValue(), "qeydi redaktə etdi");
        if (p.StartsWith("/api/notes") && DEL) return (AuditEventType.NoteDeleted.ToStorageValue(), "qeyd sildi");

        return (method, $"{method} {path}");
    }
}
