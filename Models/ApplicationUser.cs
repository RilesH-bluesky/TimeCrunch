using Microsoft.AspNetCore.Identity;

namespace TimeCrunch.Models
{

    public class ApplicationUser : IdentityUser
    {
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        public List<TaskItem> Tasks { get; set; } = new();
        public List<Goal> Goals { get; set; } = new();
        public List<Tag> Tags { get; set; } = new();
        public List<JournalEntry> JournalEntries { get; set; } = new();
    }

    public static class AppRoles
    {
        public const string User = "User";
        public const string Admin = "Admin";
    }
}
