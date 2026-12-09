using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TimeCrunch.Data;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class ATaskService
{
    private static readonly DateOnly Today = new(2026, 11, 4);

    [TestCase("")]
    [TestCase("   ")]
    public async Task ShouldRejectABlankTitle(string title)
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        TaskService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", title, null, null, null, Today);

        //Assert
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Is.EqualTo("Task Title is required"));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectAMissingDueDate()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        TaskService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", "Write report", null, null, null, null);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Due Date is required"));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectABlankTitleWhenUpdating()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        TaskService sut = new(fakeFactory);

        //Act
        var result = await sut.UpdateAsync("owner", 1, " ", null, null, null, Today);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Task Title is required"));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }
}
