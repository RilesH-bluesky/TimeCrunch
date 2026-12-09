using TimeCrunch.Models;

namespace TimeCrunch.Tests.Unit;

public class AnEnumDisplay
{
    [TestCase(TaskItemStatus.NotStarted, "Not Started")]
    [TestCase(TaskItemStatus.InProgress, "In Progress")]
    [TestCase(TaskPriority.High, "High")]
    [TestCase(GoalStatus.OnHold, "On Hold")]
    public void ShouldSplitCamelCaseIntoWords(object value, string expected)
    {
        //Arrange
        var sut = (Enum)value;

        //Act
        var text = sut.ToDisplay();

        //Assert
        Assert.That(text, Is.EqualTo(expected));
    }
}
