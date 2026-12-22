using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TaskApi.DataAccess;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        // Yeni (boş) bazada — məs. TaskApiDb_Test — bütün cədvəllər EF modelindən yaranır.
        await db.Database.EnsureCreatedAsync();

        // Mövcud SQL Server bazasında EnsureCreated yeni cədvəl/sütun yaratmır,
        // ona görə çatışmayanları məlumatı silmədən, idempotent şəkildə əlavə edirik.
        // SQL Server-də CREATE TABLE üçün OBJECT_ID, sütun üçün COL_LENGTH yoxlanılır.
        if (db.Database.IsSqlServer())
            await ApplySqlServerPatchesAsync(db);

        await SeedUserRanksAsync(db);

        // SuperAdmin seed
        var superAdminRole = UserRoleValues.ToStoredValue(UserRole.SuperAdmin);
        var superAdminExists = userManager.Users.Any(u => u.Role == superAdminRole);
        if (!superAdminExists)
        {
            var superAdmin = new AppUser
            {
                UserName = "superadmin",
                FullName = "Super Administrator",
                Role = superAdminRole
            };
            await userManager.CreateAsync(superAdmin, "SuperAdmin@123");
        }
    }

    private static async Task SeedUserRanksAsync(AppDbContext db)
    {
        var defaultRanks = new (string Name, bool IsMilitary, int? Order)[]
        {
            ("Əsgər", true, 0), ("Baş əsgər", true, 1),
            ("Kiçik çavuş", true, 2), ("Çavuş", true, 3),
            ("Baş çavuş", true, 4), ("Kiçik gizir", true, 5),
            ("Gizir", true, 6), ("Baş gizir", true, 7),
            ("Kiçik leytenant", true, 8), ("Leytenant", true, 9),
            ("Baş leytenant", true, 10), ("Kapitan", true, 11),
            ("Mayor", true, 12), ("Polkovnik-leytenant", true, 13),
            ("Polkovnik", true, 14), ("General-mayor", true, 15),
            ("General-leytenant", true, 16), ("General-polkovnik", true, 17),
            ("Ordu generalı", true, 18), ("Mülki", false, null)
        };

        var existingNames = await db.UserRanks.Select(r => r.Name).ToListAsync();
        var missing = defaultRanks
            .Where(rank => !existingNames.Contains(rank.Name, StringComparer.OrdinalIgnoreCase))
            .Select(rank => new UserRank
            {
                Name = rank.Name,
                IsMilitary = rank.IsMilitary,
                HierarchyOrder = rank.Order
            })
            .ToList();

        if (missing.Count > 0)
        {
            db.UserRanks.AddRange(missing);
            await db.SaveChangesAsync();
        }
    }

    // SQL Server 2022: mövcud bazaya çatışmayan cədvəl, indeks və sütunları əlavə edir.
    // Hər addım qoruyuculu olduğu üçün skripti bir neçə dəfə işlətmək təhlükəsizdir.
    // Aşağıdakı SQL-lərə yalnız kodda sabit yazılmış cədvəl/sütun adları daxil edilir.
#pragma warning disable EF1002
    private static async Task ApplySqlServerPatchesAsync(AppDbContext db)
    {
        var missingTables = new (string Table, string CreateSql)[]
        {
            ("UserRanks",
                "CREATE TABLE dbo.UserRanks (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Name nvarchar(450) NOT NULL, "
                + "IsMilitary bit NOT NULL, HierarchyOrder int NULL)"),
            ("Notes",
                "CREATE TABLE dbo.Notes (Id uniqueidentifier NOT NULL PRIMARY KEY, UserLogin nvarchar(max) NOT NULL, "
                + "Text nvarchar(max) NOT NULL, Details nvarchar(max) NOT NULL, IsCompleted bit NOT NULL, "
                + "CreatedAt datetime2 NOT NULL, IsDateEnabled bit NOT NULL, IsTimeEnabled bit NOT NULL, "
                + "Date nvarchar(max) NULL, Time nvarchar(max) NULL)"),
            ("ChatMessages",
                "CREATE TABLE dbo.ChatMessages (Id uniqueidentifier NOT NULL PRIMARY KEY, SenderLogin nvarchar(max) NOT NULL, "
                + "SenderName nvarchar(max) NOT NULL, ReceiverLogin nvarchar(max) NOT NULL, ReceiverName nvarchar(max) NOT NULL, "
                + "Text nvarchar(max) NOT NULL, ReplyToMessageId uniqueidentifier NULL, ReplyToSenderName nvarchar(max) NULL, "
                + "ReplyToText nvarchar(max) NULL, CreatedAt datetime2 NOT NULL, IsRead bit NOT NULL, IsDeleted bit NOT NULL, "
                + "IsEdited bit NOT NULL, FileName nvarchar(max) NULL, FileType nvarchar(max) NULL, FileBase64 nvarchar(max) NULL)"),
            ("UserNotifications",
                "CREATE TABLE dbo.UserNotifications (Id uniqueidentifier NOT NULL PRIMARY KEY, UserId uniqueidentifier NOT NULL, "
                + "Type nvarchar(max) NOT NULL, Title nvarchar(max) NOT NULL, Message nvarchar(max) NOT NULL, "
                + "CreatedAt datetime2 NOT NULL, IsRead bit NOT NULL, ReadAt datetime2 NULL, "
                + "RelatedEntityType nvarchar(max) NULL, RelatedEntityId uniqueidentifier NULL, "
                + "FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE)"),
            ("UserFavorites",
                "CREATE TABLE dbo.UserFavorites (Id uniqueidentifier NOT NULL PRIMARY KEY, OwnerUserId uniqueidentifier NOT NULL, "
                + "FavoriteUserId uniqueidentifier NOT NULL, CreatedAt datetime2 NOT NULL, "
                + "FOREIGN KEY (OwnerUserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE, "
                + "FOREIGN KEY (FavoriteUserId) REFERENCES dbo.AspNetUsers (Id), "
                + "CONSTRAINT UQ_UserFavorites_OwnerUserId_FavoriteUserId UNIQUE (OwnerUserId, FavoriteUserId))"),
            ("UserTaskFavorites",
                "CREATE TABLE dbo.UserTaskFavorites (Id uniqueidentifier NOT NULL PRIMARY KEY, OwnerUserId uniqueidentifier NOT NULL, "
                + "TaskId uniqueidentifier NOT NULL, CreatedAt datetime2 NOT NULL, "
                + "FOREIGN KEY (OwnerUserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE, "
                + "FOREIGN KEY (TaskId) REFERENCES dbo.Tasks (Id) ON DELETE CASCADE, "
                + "CONSTRAINT UQ_UserTaskFavorites_OwnerUserId_TaskId UNIQUE (OwnerUserId, TaskId))"),
            ("TaskCommentReads",
                "CREATE TABLE dbo.TaskCommentReads (CommentId uniqueidentifier NOT NULL, UserId uniqueidentifier NOT NULL, "
                + "ReadAt datetime2 NOT NULL, PRIMARY KEY (CommentId, UserId), "
                + "FOREIGN KEY (CommentId) REFERENCES dbo.TaskComments (Id) ON DELETE CASCADE, "
                + "FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id))"),
            ("SubTaskAssignments",
                "CREATE TABLE dbo.SubTaskAssignments (SubTaskId uniqueidentifier NOT NULL, AssigneeId uniqueidentifier NOT NULL, "
                + "PRIMARY KEY (SubTaskId, AssigneeId), "
                + "FOREIGN KEY (SubTaskId) REFERENCES dbo.SubTasks (Id) ON DELETE CASCADE, "
                + "FOREIGN KEY (AssigneeId) REFERENCES dbo.AspNetUsers (Id))")
        };

        foreach (var (table, createSql) in missingTables)
        {
            await db.Database.ExecuteSqlRawAsync(
                $"IF OBJECT_ID(N'dbo.{table}', N'U') IS NULL BEGIN {createSql}; END;");
        }

        await CreateIndexIfMissingAsync(db, "UserRanks", "IX_UserRanks_Name", "Name", unique: true);
        await CreateIndexIfMissingAsync(db, "UserNotifications", "IX_UserNotifications_UserId_IsRead_CreatedAt", "UserId, IsRead, CreatedAt");
        await CreateIndexIfMissingAsync(db, "SubTaskAssignments", "IX_SubTaskAssignments_AssigneeId", "AssigneeId");
        await CreateIndexIfMissingAsync(db, "UserFavorites", "IX_UserFavorites_OwnerUserId_FavoriteUserId", "OwnerUserId, FavoriteUserId", unique: true);
        await CreateIndexIfMissingAsync(db, "UserTaskFavorites", "IX_UserTaskFavorites_OwnerUserId_TaskId", "OwnerUserId, TaskId", unique: true);

        var missingColumns = new (string Table, string Column, string Definition)[]
        {
            // TaskAssignments
            ("TaskAssignments", "IsObserver", "bit NOT NULL DEFAULT (0)"),
            ("TaskAssignments", "IsSeen", "bit NOT NULL DEFAULT (0)"),
            ("TaskAssignments", "IsInformational", "bit NOT NULL DEFAULT (0)"),
            ("TaskAssignments", "DelegatedById", "uniqueidentifier NULL"),
            ("TaskAssignments", "StatusChangedAt", "datetime2 NULL"),
            ("TaskAssignments", "IsInfoAcknowledged", "bit NOT NULL DEFAULT (0)"),
            ("TaskAssignments", "InfoAcknowledgedAt", "datetime2 NULL"),
            // Institutions
            ("Institutions", "Logo", "nvarchar(max) NULL"),
            // Tasks
            ("Tasks", "CreatorHasNewMessage", "bit NOT NULL DEFAULT (0)"),
            ("Tasks", "CompletionApprovalStatus", "int NOT NULL DEFAULT (0)"),
            ("Tasks", "CompletionSubmittedById", "uniqueidentifier NULL"),
            ("Tasks", "CompletionSubmittedAt", "datetime2 NULL"),
            ("Tasks", "CompletionReviewedById", "uniqueidentifier NULL"),
            ("Tasks", "CompletionReviewedAt", "datetime2 NULL"),
            // TaskComments
            ("TaskComments", "FileName", "nvarchar(max) NULL"),
            ("TaskComments", "FileSize", "bigint NOT NULL DEFAULT (0)"),
            ("TaskComments", "ContentType", "nvarchar(max) NULL"),
            ("TaskComments", "Base64Data", "nvarchar(max) NULL"),
            ("TaskComments", "ReplyToCommentId", "uniqueidentifier NULL"),
            ("TaskComments", "ReplyToAuthorName", "nvarchar(max) NULL"),
            ("TaskComments", "ReplyToText", "nvarchar(max) NULL"),
            ("TaskComments", "IsDeleted", "bit NOT NULL DEFAULT (0)"),
            ("TaskComments", "DeletedAt", "datetime2 NULL"),
            // SubTasks
            ("SubTasks", "AssigneeId", "uniqueidentifier NULL"),
            ("SubTasks", "CompletedById", "uniqueidentifier NULL"),
            ("SubTasks", "ApprovalStatus", "int NOT NULL DEFAULT (0)"),
            ("SubTasks", "SubmittedById", "uniqueidentifier NULL"),
            ("SubTasks", "SubmittedAt", "datetime2 NULL"),
            ("SubTasks", "ReviewedById", "uniqueidentifier NULL"),
            ("SubTasks", "ReviewedAt", "datetime2 NULL"),
            // AspNetUsers
            ("AspNetUsers", "FatherName", "nvarchar(max) NULL"),
            ("AspNetUsers", "Rank", "nvarchar(max) NULL"),
            ("AspNetUsers", "Position", "nvarchar(max) NULL"),
            // ChatMessages
            ("ChatMessages", "ReplyToMessageId", "uniqueidentifier NULL"),
            ("ChatMessages", "ReplyToSenderName", "nvarchar(max) NULL"),
            ("ChatMessages", "ReplyToText", "nvarchar(max) NULL")
        };

        foreach (var (table, column, definition) in missingColumns)
            await AddColumnIfMissingAsync(db, table, column, definition);

        // Tamamlanmış köhnə sətirlərə təsdiq statusu 3 (Approved) yazılır.
        await db.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID(N'dbo.Tasks', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.Tasks', N'IsCompleted') IS NOT NULL
               AND COL_LENGTH(N'dbo.Tasks', N'CompletionApprovalStatus') IS NOT NULL
            BEGIN
                UPDATE dbo.Tasks SET CompletionApprovalStatus = 3
                WHERE IsCompleted = 1 AND CompletionApprovalStatus = 0;
            END;");
        await db.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID(N'dbo.SubTasks', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.SubTasks', N'IsCompleted') IS NOT NULL
               AND COL_LENGTH(N'dbo.SubTasks', N'ApprovalStatus') IS NOT NULL
            BEGIN
                UPDATE dbo.SubTasks SET ApprovalStatus = 3
                WHERE IsCompleted = 1 AND ApprovalStatus = 0;
            END;");
        await db.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID(N'dbo.SubTaskAssignments', N'U') IS NOT NULL
               AND OBJECT_ID(N'dbo.SubTasks', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.SubTasks', N'AssigneeId') IS NOT NULL
            BEGIN
                INSERT INTO dbo.SubTaskAssignments (SubTaskId, AssigneeId)
                SELECT s.Id, s.AssigneeId FROM dbo.SubTasks s
                WHERE s.AssigneeId IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM dbo.SubTaskAssignments a
                                  WHERE a.SubTaskId = s.Id AND a.AssigneeId = s.AssigneeId);
            END;");
    }

    private static async Task AddColumnIfMissingAsync(AppDbContext db, string table, string column, string definition)
    {
        await db.Database.ExecuteSqlRawAsync(
            $"IF OBJECT_ID(N'dbo.{table}', N'U') IS NOT NULL "
            + $"AND COL_LENGTH(N'dbo.{table}', N'{column}') IS NULL "
            + $"BEGIN ALTER TABLE dbo.[{table}] ADD [{column}] {definition}; END;");
    }

    private static async Task CreateIndexIfMissingAsync(AppDbContext db, string table, string index, string columns, bool unique = false)
    {
        var uniqueSql = unique ? "UNIQUE " : string.Empty;
        await db.Database.ExecuteSqlRawAsync(
            $"IF OBJECT_ID(N'dbo.{table}', N'U') IS NOT NULL "
            + $"AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{index}' AND object_id = OBJECT_ID(N'dbo.{table}')) "
            + $"BEGIN CREATE {uniqueSql}INDEX [{index}] ON dbo.[{table}] ({columns}); END;");
    }
#pragma warning restore EF1002
}
