using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class AServiceResult
{
    [Test]
    public void ShouldSucceedWithNoErrorWhenOk()
    {
        //Arrange / Act
        var sut = ServiceResult.Ok();

        //Assert
        Assert.That(sut.Succeeded, Is.True);
        Assert.That(sut.Error, Is.Null);
    }

    [Test]
    public void ShouldFailAndCarryTheMessageWhenFailed()
    {
        //Arrange / Act
        var sut = ServiceResult.Fail("Task Title is required");

        //Assert
        Assert.That(sut.Succeeded, Is.False);
        Assert.That(sut.Error, Is.EqualTo("Task Title is required"));
    }
}
