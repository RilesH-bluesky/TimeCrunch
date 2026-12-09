using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TimeCrunch.Data;
using TimeCrunch.Models;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class AGoalService
{
    [Test]
    public async Task ShouldRejectABlankTitle()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        GoalService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", " ", null, GoalType.Qualitative, 0, 0, null);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Goal Title is required."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [TestCase(0.0)]
    [TestCase(-1.0)]
    public async Task ShouldRejectAQuantitativeGoalWithoutAPositiveTarget(double target)
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        GoalService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", "Read books", null, GoalType.Quantitative, target, 0, null);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Target must be greater than 0."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectANegativeCurrentValue()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        GoalService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", "Read books", null, GoalType.Quantitative, 12, -1, null);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Current value cannot be negative."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectNegativeProgress()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        GoalService sut = new(fakeFactory);

        //Act
        var result = await sut.UpdateProgressAsync("owner", 1, -0.5);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Progress cannot be negative."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }
}
