using TimeCrunch.Models;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class ATaskPrioritizer
{
    private static readonly DateOnly Today = new(2026, 11, 4);

    private static string[] Names(IEnumerable<TaskItem> tasks) => tasks.Select(t => t.Name).ToArray();

    [Test]
    public void ShouldRankTheSoonerDueDateFirst()
    {
        //Arrange
        TaskItem later = new() { Name = "later", DueDate = Today.AddDays(2) };
        TaskItem sooner = new() { Name = "sooner", DueDate = Today.AddDays(1) };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { later, sooner });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "sooner", "later" }));
    }

    [Test]
    public void ShouldLetDueDateBeatPriority()
    {
        //Arrange
        TaskItem dueSoon = new() { Name = "soon", DueDate = Today };
        TaskItem dueLaterHigh = new()
        {
            Name = "later", DueDate = Today.AddDays(1),
            Priority = TaskPriority.High, Difficulty = TaskDifficulty.Hard
        };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { dueLaterHigh, dueSoon });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "soon", "later" }));
    }

    [Test]
    public void ShouldRankHigherPriorityFirstOnTheSameDayAndNoPriorityLast()
    {
        //Arrange
        TaskItem none = new() { Name = "none", DueDate = Today };
        TaskItem low = new() { Name = "low", DueDate = Today, Priority = TaskPriority.Low };
        TaskItem high = new() { Name = "high", DueDate = Today, Priority = TaskPriority.High };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { none, low, high });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "high", "low", "none" }));
    }

    [Test]
    public void ShouldRankHarderFirstWhenDueDateAndPriorityMatch()
    {
        //Arrange
        TaskItem none = new() { Name = "none", DueDate = Today, Priority = TaskPriority.High };
        TaskItem easy = new() { Name = "easy", DueDate = Today, Priority = TaskPriority.High, Difficulty = TaskDifficulty.Easy };
        TaskItem hard = new() { Name = "hard", DueDate = Today, Priority = TaskPriority.High, Difficulty = TaskDifficulty.Hard };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { none, easy, hard });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "hard", "easy", "none" }));
    }

    [Test]
    public void ShouldRankByDueDateAloneWhenNoPriorityOrDifficultyIsSet()
    {
        //Arrange
        TaskItem c = new() { Name = "c", DueDate = Today.AddDays(3) };
        TaskItem a = new() { Name = "a", DueDate = Today.AddDays(1) };
        TaskItem b = new() { Name = "b", DueDate = Today.AddDays(2) };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { c, a, b });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "a", "b", "c" }));
    }

    [Test]
    public void ShouldFallBackToTheTitleWhenCompletelyTied()
    {
        //Arrange
        TaskItem beta = new() { Name = "beta", DueDate = Today };
        TaskItem alpha = new() { Name = "alpha", DueDate = Today };

        //Act
        var ranked = TaskPrioritizer.Rank(new[] { beta, alpha });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "alpha", "beta" }));
    }

    [Test]
    public void ShouldPutCompletedTasksLastWithTheNewestFirst()
    {
        //Arrange
        TaskItem open = new() { Name = "open", DueDate = Today.AddDays(9) };
        TaskItem doneEarly = new()
        {
            Name = "done-early", DueDate = Today,
            Status = TaskItemStatus.Completed, CompletedUtc = new DateTime(2026, 11, 1)
        };
        TaskItem doneLate = new()
        {
            Name = "done-late", DueDate = Today,
            Status = TaskItemStatus.Completed, CompletedUtc = new DateTime(2026, 11, 3)
        };

        //Act
        var ranked = TaskPrioritizer.RankWithCompletedLast(new[] { doneEarly, open, doneLate });

        //Assert
        Assert.That(Names(ranked), Is.EqualTo(new[] { "open", "done-late", "done-early" }));
    }
}
