using System.ComponentModel.DataAnnotations;

namespace TimeCrunch.Models
{
    public class JournalEntry
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }
    }
}
