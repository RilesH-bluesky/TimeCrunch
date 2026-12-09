using System.ComponentModel.DataAnnotations;

namespace TimeCrunch.Models
{
    public class Goal : IObjective
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        public DateOnly? DueDate { get; set; }

        public GoalStatus Status { get; set; } = GoalStatus.NotStarted;

        public GoalType Type { get; set; } = GoalType.Qualitative;

        // Quantitative goals only: the number the user is aiming for (e.g. 12 books).
        public double? TargetValue { get; set; }

        // Quantitative goals only: progress so far, updated manually by the user.
        public double? CurrentValue { get; set; }

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        public List<TaskItem> Tasks { get; set; } = new();

        // Attached tasks that are completed, and how many are attached (needs Tasks loaded).
        public (int Done, int Total) TaskCompletion() =>
            (Tasks.Count(t => t.Status == TaskItemStatus.Completed), Tasks.Count);

        // Percent (0-100) of tasks completed, or null when no tasks are attached.
        public double? TaskCompletionPercent()
        {
            var (done, total) = TaskCompletion();
            return total == 0 ? null : done * 100.0 / total;
        }

        // Quantitative goals only: current/target as a percent (0-100), otherwise null.
        public double? NumericPercent() =>
            Type == GoalType.Quantitative && TargetValue is > 0
                ? Math.Min(100, (CurrentValue ?? 0) / TargetValue.Value * 100)
                : null;
    }
}
