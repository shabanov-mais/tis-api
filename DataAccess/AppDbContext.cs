using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TaskApi.DataAccess
{
    public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<TaskAssignment> TaskAssignments => Set<TaskAssignment>();
        public DbSet<TaskComment> TaskComments => Set<TaskComment>();
        public DbSet<TaskCommentRead> TaskCommentReads => Set<TaskCommentRead>();
        public DbSet<TaskFile> TaskFiles => Set<TaskFile>();
        public DbSet<Announcement> Announcements => Set<Announcement>();
        public DbSet<AnnouncementRead> AnnouncementReads => Set<AnnouncementRead>();
        public DbSet<ActivityLogItem> ActivityLogs => Set<ActivityLogItem>();
        public DbSet<Institution> Institutions => Set<Institution>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<Note> Notes => Set<Note>();
        public DbSet<SubTask> SubTasks => Set<SubTask>();
        public DbSet<SubTaskAssignment> SubTaskAssignments => Set<SubTaskAssignment>();
        public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
        public DbSet<UserRank> UserRanks => Set<UserRank>();
        public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();
        public DbSet<UserTaskFavorite> UserTaskFavorites => Set<UserTaskFavorite>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UserRank>()
                .HasIndex(r => r.Name)
                .IsUnique();

            builder.Entity<UserFavorite>()
                .ToTable("UserFavorites");

            builder.Entity<UserFavorite>()
                .HasIndex(f => new { f.OwnerUserId, f.FavoriteUserId })
                .IsUnique();

            builder.Entity<UserFavorite>()
                .HasOne(f => f.OwnerUser)
                .WithMany()
                .HasForeignKey(f => f.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserFavorite>()
                .HasOne(f => f.FavoriteUser)
                .WithMany()
                .HasForeignKey(f => f.FavoriteUserId)
                // SQL Server eyni cədvələ iki CascadeDelete yoluna icazə vermir (multiple cascade paths)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<UserTaskFavorite>()
                .ToTable("UserTaskFavorites");

            builder.Entity<UserTaskFavorite>()
                .HasIndex(f => new { f.OwnerUserId, f.TaskId })
                .IsUnique();

            builder.Entity<UserTaskFavorite>()
                .HasOne(f => f.OwnerUser)
                .WithMany()
                .HasForeignKey(f => f.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserTaskFavorite>()
                .HasOne(f => f.Task)
                .WithMany()
                .HasForeignKey(f => f.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            // NoAction: Institution silinəndə AppUser.InstitutionId-ni silməzdən əvvəl
            // kodda null etmək lazımdır (MSSQL çoxlu cascade yoluna icazə vermir)
            builder.Entity<Institution>().ToTable("Institutions");
            builder.Entity<Department>().ToTable("Departments");

            builder.Entity<AppUser>()
                .HasOne(u => u.Institution)
                .WithMany(m => m.Users)
                .HasForeignKey(u => u.InstitutionId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<AppUser>()
                .HasOne(u => u.DepartmentEntity)
                .WithMany(b => b.Users)
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Department>()
                .HasOne(b => b.Institution)
                .WithMany(m => m.Departments)
                .HasForeignKey(b => b.InstitutionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TaskItem>()
                .HasOne(t => t.Creator)
                .WithMany(u => u.CreatedTasks)
                .HasForeignKey(t => t.CreatorId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<TaskAssignment>()
                .HasOne(ta => ta.Task)
                .WithMany(t => t.Assignments)
                .HasForeignKey(ta => ta.TaskId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<TaskAssignment>()
                .HasOne(ta => ta.Assignee)
                .WithMany(u => u.Assignments)
                .HasForeignKey(ta => ta.AssigneeId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<SubTask>()
                .HasOne(s => s.Assignee)
                .WithMany()
                .HasForeignKey(s => s.AssigneeId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<SubTask>()
                .HasOne(s => s.CompletedBy)
                .WithMany()
                .HasForeignKey(s => s.CompletedById)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<SubTaskAssignment>()
                .ToTable("SubTaskAssignments");

            builder.Entity<SubTaskAssignment>()
                .HasKey(a => new { a.SubTaskId, a.AssigneeId });

            builder.Entity<SubTaskAssignment>()
                .HasOne(a => a.SubTask)
                .WithMany(s => s.AssigneeAssignments)
                .HasForeignKey(a => a.SubTaskId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SubTaskAssignment>()
                .HasOne(a => a.Assignee)
                .WithMany()
                .HasForeignKey(a => a.AssigneeId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<UserNotification>()
                .ToTable("UserNotifications");

            builder.Entity<UserNotification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserNotification>()
                .HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });

            builder.Entity<TaskCommentRead>()
                .ToTable("TaskCommentReads");

            builder.Entity<TaskCommentRead>()
                .HasKey(r => new { r.CommentId, r.UserId });

            builder.Entity<TaskCommentRead>()
                .HasOne(r => r.Comment)
                .WithMany(c => c.ReadReceipts)
                .HasForeignKey(r => r.CommentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TaskCommentRead>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
