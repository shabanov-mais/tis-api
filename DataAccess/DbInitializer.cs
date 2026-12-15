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

        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS UserRanks (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL COLLATE NOCASE UNIQUE,
                IsMilitary INTEGER NOT NULL,
                HierarchyOrder INTEGER NULL
            );");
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
        foreach (var rank in defaultRanks)
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT OR IGNORE INTO UserRanks (Name, IsMilitary, HierarchyOrder)
                VALUES ({rank.Name}, {rank.IsMilitary}, {rank.Order});");
        // MSSQL-ə keçiddə EnsureCreatedAsync() əvəzinə Migration istifadə et:
        //   1) Terminaldə: dotnet ef migrations add InitialCreate
        //   2) Terminaldə: dotnet ef database update
        // Bundan sonra EnsureCreatedAsync() və aşağıdakı bütün ExecuteSqlRawAsync bloklarını SİL —
        // MSSQL-də cədvəllər migration vasitəsilə yaranır, manual SQL lazım deyil.

        // SQLite üçün Notes cədvəli
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS Notes (
                Id TEXT NOT NULL PRIMARY KEY,
                UserLogin TEXT NOT NULL DEFAULT '',
                Text TEXT NOT NULL DEFAULT '',
                Details TEXT NOT NULL DEFAULT '',
                IsCompleted INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                IsDateEnabled INTEGER NOT NULL DEFAULT 0,
                IsTimeEnabled INTEGER NOT NULL DEFAULT 0,
                Date TEXT,
                Time TEXT
            );");

        // SQLite üçün ChatMessages cədvəli
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS ChatMessages (
                Id TEXT NOT NULL PRIMARY KEY,
                SenderLogin TEXT NOT NULL DEFAULT '',
                SenderName TEXT NOT NULL DEFAULT '',
                ReceiverLogin TEXT NOT NULL DEFAULT '',
                ReceiverName TEXT NOT NULL DEFAULT '',
                Text TEXT NOT NULL DEFAULT '',
                ReplyToMessageId TEXT,
                ReplyToSenderName TEXT,
                ReplyToText TEXT,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                IsRead INTEGER NOT NULL DEFAULT 0,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                IsEdited INTEGER NOT NULL DEFAULT 0,
                FileName TEXT,
                FileType TEXT,
                FileBase64 TEXT
            );");
        await EnsureChatReplyColumnsAsync(db);

        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS UserNotifications (
                Id TEXT NOT NULL PRIMARY KEY,
                UserId TEXT NOT NULL,
                Type TEXT NOT NULL,
                Title TEXT NOT NULL,
                Message TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                IsRead INTEGER NOT NULL DEFAULT 0,
                ReadAt TEXT,
                RelatedEntityType TEXT,
                RelatedEntityId TEXT,
                FOREIGN KEY (UserId) REFERENCES AspNetUsers (Id) ON DELETE CASCADE
            );");
        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_UserNotifications_UserId_IsRead_CreatedAt ON UserNotifications (UserId, IsRead, CreatedAt);");

        // SQLite üçün UserFavorites cədvəli (mövcud DB-lərdə EnsureCreated yeni cədvəl yaratmır)
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS UserFavorites (
                Id TEXT NOT NULL PRIMARY KEY,
                OwnerUserId TEXT NOT NULL,
                FavoriteUserId TEXT NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (OwnerUserId) REFERENCES AspNetUsers (Id) ON DELETE CASCADE,
                FOREIGN KEY (FavoriteUserId) REFERENCES AspNetUsers (Id) ON DELETE CASCADE,
                UNIQUE (OwnerUserId, FavoriteUserId)
            );");

        // SQLite üçün UserTaskFavorites cədvəli (mövcud DB-lərdə EnsureCreated yeni cədvəl yaratmır)
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS UserTaskFavorites (
                Id TEXT NOT NULL PRIMARY KEY,
                OwnerUserId TEXT NOT NULL,
                TaskId TEXT NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (OwnerUserId) REFERENCES AspNetUsers (Id) ON DELETE CASCADE,
                FOREIGN KEY (TaskId) REFERENCES Tasks (Id) ON DELETE CASCADE,
                UNIQUE (OwnerUserId, TaskId)
            );");

        // SQLite üçün IsObserver sütunu
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE TaskAssignments ADD COLUMN IsObserver INTEGER NOT NULL DEFAULT 0;");
        }
        catch { }

        // SQLite üçün IsSeen sütunu
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE TaskAssignments ADD COLUMN IsSeen INTEGER NOT NULL DEFAULT 0;");
        }
        catch { }

        // SQLite üçün IsInformational sütunu (yalnız məlumat xarakterli təyinat)
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE TaskAssignments ADD COLUMN IsInformational INTEGER NOT NULL DEFAULT 0;");
        }
        catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskAssignments ADD COLUMN DelegatedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskAssignments ADD COLUMN StatusChangedAt TEXT NULL;"); } catch { }

        // SQLite üçün məlumatın qəbul edilməsi sütunları
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE TaskAssignments ADD COLUMN IsInfoAcknowledged INTEGER NOT NULL DEFAULT 0;");
        }
        catch { }
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE TaskAssignments ADD COLUMN InfoAcknowledgedAt TEXT;");
        }
        catch { }

        // SQLite üçün Institution Logo sütunu
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Institutions ADD COLUMN Logo TEXT;");
        }
        catch { }

        // SQLite üçün TaskItem — CreatorHasNewMessage sütunu
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CreatorHasNewMessage INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CompletionApprovalStatus INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CompletionSubmittedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CompletionSubmittedAt TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CompletionReviewedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tasks ADD COLUMN CompletionReviewedAt TEXT NULL;"); } catch { }
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE Tasks SET CompletionApprovalStatus = 3 WHERE IsCompleted = 1 AND CompletionApprovalStatus = 0;");

        // SQLite üçün TaskComments — mesaj fayl qoşmaları
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN FileName TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN FileSize INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN ContentType TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN Base64Data TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN ReplyToCommentId TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN ReplyToAuthorName TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN ReplyToText TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN IsDeleted INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE TaskComments ADD COLUMN DeletedAt TEXT NULL;"); } catch { }
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS TaskCommentReads (
                CommentId TEXT NOT NULL,
                UserId TEXT NOT NULL,
                ReadAt TEXT NOT NULL,
                PRIMARY KEY (CommentId, UserId),
                FOREIGN KEY (CommentId) REFERENCES TaskComments(Id) ON DELETE CASCADE,
                FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION
            );");

        // SQLite üçün SubTasks — ayrıca icraçı
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN AssigneeId TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN CompletedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN ApprovalStatus INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN SubmittedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN SubmittedAt TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN ReviewedById TEXT NULL;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE SubTasks ADD COLUMN ReviewedAt TEXT NULL;"); } catch { }
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE SubTasks SET ApprovalStatus = 3 WHERE IsCompleted = 1 AND ApprovalStatus = 0;");
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS SubTaskAssignments (
                SubTaskId TEXT NOT NULL,
                AssigneeId TEXT NOT NULL,
                PRIMARY KEY (SubTaskId, AssigneeId),
                FOREIGN KEY (SubTaskId) REFERENCES SubTasks (Id) ON DELETE CASCADE,
                FOREIGN KEY (AssigneeId) REFERENCES AspNetUsers (Id) ON DELETE NO ACTION
            );");
        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_SubTaskAssignments_AssigneeId ON SubTaskAssignments (AssigneeId);");
        await db.Database.ExecuteSqlRawAsync(@"
            INSERT OR IGNORE INTO SubTaskAssignments (SubTaskId, AssigneeId)
            SELECT Id, AssigneeId FROM SubTasks WHERE AssigneeId IS NOT NULL;");

        // SQLite üçün AppUser — FatherName, Rank, Position sütunları
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE AspNetUsers ADD COLUMN FatherName TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE AspNetUsers ADD COLUMN Rank TEXT;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE AspNetUsers ADD COLUMN Position TEXT;"); } catch { }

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

    private static async Task EnsureChatReplyColumnsAsync(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var existingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await db.Database.OpenConnectionAsync();
        try
        {
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info(\"ChatMessages\");";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    existingColumns.Add(reader.GetString(1));
            }

            foreach (var column in new[] { "ReplyToMessageId", "ReplyToSenderName", "ReplyToText" })
            {
                if (existingColumns.Contains(column))
                    continue;

                await using var alter = connection.CreateCommand();
                alter.CommandText = $"ALTER TABLE \"ChatMessages\" ADD COLUMN \"{column}\" TEXT;";
                await alter.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
