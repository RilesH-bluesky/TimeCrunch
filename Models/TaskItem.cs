using System.ComponentModel.DataAnnotations;

namespace TimeCrunch.Models
{

    public class TaskItem : IObjective
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateOnly DueDate { get; set; }

        public TaskItemStatus Status { get; set; } = TaskItemStatus.NotStarted;

        public TaskPriority? Priority { get; set; }

        public TaskDifficulty? Difficulty { get; set; }

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedUtc { get; set; }

        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        public List<Tag> Tags { get; set; } = new();
        public List<Goal> Goals { get; set; } = new();
    }
}
