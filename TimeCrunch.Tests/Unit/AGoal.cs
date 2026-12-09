using TimeCrunch.Models;

namespace TimeCrunch.Tests.Unit;

public class AGoal
{
    [Test]
    public void ShouldCountOnlyCompletedTasksAsDone()
    {
        //Arrange
        Goal sut = new();
        sut.Tasks.Add(new TaskItem { Name = "done", Status = TaskItemStatus.Completed });
        sut.Tasks.Add(new TaskItem { Name = "open" });
        sut.Tasks.Add(new TaskItem { Name = "started", Status = TaskItemStatus.InProgress });

        //Act
        var (done, total) = sut.TaskCompletion();

        //Assert
        Assert.That((done, total), Is.EqualTo((1, 3)));
    }

    [Test]
    public void ShouldHaveNoTaskPercentWhenItHasNoTasks()
    {
        //Arrange
        Goal sut = new();

        //Act
        var percent = sut.TaskCompletionPercent();

        //Assert
        Assert.That(percent, Is.Null);
    }

    [Test]
    public void ShouldReportQuarterOfTheTasksDone()
    {
        //Arrange
        Goal sut = new();
        sut.Tasks.Add(new TaskItem { Status = TaskItemStatus.Completed });
        sut.Tasks.Add(new TaskItem());
        sut.Tasks.Add(new TaskItem());
        sut.Tasks.Add(new TaskItem());

        //Act
        var percent = sut.TaskCompletionPercent();

        //Assert
        Assert.That(percent, Is.EqualTo(25.0));
    }

    [Test]
    public void ShouldHaveNoNumericPercentWhenQualitative()
    {
        //Arrange
        Goal sut = new() { Type = GoalType.Qualitative, TargetValue = 10, CurrentValue = 5 };

        //Act
        var percent = sut.NumericPercent();

        //Assert
        Assert.That(percent, Is.Null);
    }

    [TestCase(null)]
    [TestCase(0.0)]
    public void ShouldHaveNoNumericPercentWithoutATarget(double? target)
    {
        //Arrange
        Goal sut = new() { Type = GoalType.Quantitative, TargetValue = target, CurrentValue = 5 };

        //Act
        var percent = sut.NumericPercent();

        //Assert
        Assert.That(percent, Is.Null);
    }

    [Test]
    public void ShouldReportThreeOfTwelveAsTwentyFivePercent()
    {
        //Arrange
        Goal sut = new() { Type = GoalType.Quantitative, TargetValue = 12, CurrentValue = 3 };

        //Act
        var percent = sut.NumericPercent();

        //Assert
        Assert.That(percent, Is.EqualTo(25.0));
    }

    [Test]
    public void ShouldCapTheNumericPercentAtOneHundred()
    {
        //Arrange
        Goal sut = new() { Type = GoalType.Quantitative, TargetValue = 10, CurrentValue = 15 };

        //Act
        var percent = sut.NumericPercent();

        //Assert
        Assert.That(percent, Is.EqualTo(100.0));
    }

    [Test]
    public void ShouldTreatAMissingCurrentValueAsZero()
    {
        //Arrange
        Goal sut = new() { Type = GoalType.Quantitative, TargetValue = 10, CurrentValue = null };

        //Act
        var percent = sut.NumericPercent();

        //Assert
        Assert.That(percent, Is.EqualTo(0.0));
    }
}
