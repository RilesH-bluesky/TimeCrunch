using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TimeCrunch.Data;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class ATagService
{
    [TestCase("")]
    [TestCase("   ")]
    public async Task ShouldRejectABlankName(string name)
    {
        //Arrange
        IDbContextFactory<AppDbContext> fakeFactory = Substitute.For<IDbContextFactory<AppDbContext>>();
        TagService sut = new(fakeFactory);

        //Act
        var result = await sut.CreateAsync("owner", name);

        //Assert
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Is.EqualTo("Tag Name Missing"));
        Assert.That(fakeFactory.ReceivedCalls(), Is.Empty);
    }
}
