namespace TimeCrunch.Models
{
    public enum TaskItemStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Completed = 2
    }

    public enum TaskPriority
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum TaskDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public enum GoalStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Achieved = 2,
        OnHold = 3
    }

    public enum GoalType
    {
        Qualitative = 0,
        Quantitative = 1
    }
}
