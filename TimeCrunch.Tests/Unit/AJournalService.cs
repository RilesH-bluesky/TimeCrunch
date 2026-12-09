using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TimeCrunch.Data;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

// REQ017 validation. The database factory is a fake: an invalid entry must be refused
// before any database work starts.
public class AJournalService
{
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task ShouldRejectAMissingTitle(string? title)
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        JournalService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", title, "Some thoughts");

        //Assert
        Assert.That(result.Error, Is.EqualTo("Journal Title is required."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectATitleLongerThan200Characters()
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        JournalService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", new string('a', 201), null);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Journal Title must be 200 characters or fewer."));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public void ShouldAcceptATitleOfExactly200Characters()
    {
        //Act
        var result = JournalService.Validate(new string('a', 200), null);

        //Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void ShouldRejectContentLongerThanTheLimit()
    {
        //Act
        var result = JournalService.Validate("Title", new string('x', JournalService.MaxContentLength + 1));

        //Assert
        Assert.That(result?.Error, Does.StartWith("Journal Content must be"));
    }
}
