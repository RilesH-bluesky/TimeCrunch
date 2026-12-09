using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

public class ACurrentUserService
{
    private static CurrentUserService BuildFor(ClaimsPrincipal principal)
    {
        AuthenticationStateProvider fakeProvider = Substitute.For<AuthenticationStateProvider>();
        fakeProvider.GetAuthenticationStateAsync().Returns(Task.FromResult(new AuthenticationState(principal)));
        return new CurrentUserService(fakeProvider);
    }

    [Test]
    public async Task ShouldReturnTheIdOfTheSignedInUser()
    {
        //Arrange
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "user-123") }, "TestAuth");
        CurrentUserService sut = BuildFor(new ClaimsPrincipal(identity));

        //Act
        var id = await sut.GetUserIdAsync();

        //Assert
        Assert.That(id, Is.EqualTo("user-123"));
    }

    [Test]
    public async Task ShouldReturnNullForAnAnonymousUser()
    {
        //Arrange
        CurrentUserService sut = BuildFor(new ClaimsPrincipal(new ClaimsIdentity()));

        //Act
        var id = await sut.GetUserIdAsync();

        //Assert
        Assert.That(id, Is.Null);
    }

    [Test]
    public async Task ShouldReturnNullWhenTheUserHasNoIdClaim()
    {
        //Arrange
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "riley") }, "TestAuth");
        CurrentUserService sut = BuildFor(new ClaimsPrincipal(identity));

        //Act
        var id = await sut.GetUserIdAsync();

        //Assert
        Assert.That(id, Is.Null);
    }
}
