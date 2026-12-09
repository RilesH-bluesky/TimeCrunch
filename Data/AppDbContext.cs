using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TimeCrunch.Models;

namespace TimeCrunch.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<Goal> Goals => Set<Goal>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Every record belongs to one user. Deleting a user removes their data.
            builder.Entity<TaskItem>()
                .HasOne(t => t.Owner).WithMany(u => u.Tasks)
                .HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Goal>()
                .HasOne(g => g.Owner).WithMany(u => u.Goals)
                .HasForeignKey(g => g.OwnerId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Tag>()
                .HasOne(t => t.Owner).WithMany(u => u.Tags)
                .HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<JournalEntry>()
                .HasOne(j => j.Owner).WithMany(u => u.JournalEntries)
                .HasForeignKey(j => j.OwnerId).OnDelete(DeleteBehavior.Cascade);

            // REQ010: "Tag Name Exists" - names are unique per user.
            builder.Entity<Tag>()
                .HasIndex(t => new { t.OwnerId, t.Name }).IsUnique();

            // REQ016: a goal has many tasks and a task can belong to many goals.
            // EF creates the join table (GoalTaskItem) from the two collection navigations.
            // Tag <-> TaskItem is likewise many-to-many (REQ011).

            // Store enums as readable text in the database.
            builder.Entity<TaskItem>().Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            builder.Entity<TaskItem>().Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            builder.Entity<TaskItem>().Property(t => t.Difficulty).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Goal>().Property(g => g.Status).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Goal>().Property(g => g.Type).HasConversion<string>().HasMaxLength(20);
        }
    }
}
