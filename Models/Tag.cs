using System.ComponentModel.DataAnnotations;

namespace TimeCrunch.Models
{
    // A reusable label owned by one user (names are unique per user).
    public class Tag
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        public List<TaskItem> Tasks { get; set; } = new();
    }
}
