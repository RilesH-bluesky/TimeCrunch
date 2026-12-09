namespace TimeCrunch.AcceptanceTests.Steps;

// Steps about accounts and signing in (REQ001-REQ005). Each step is one or two calls.
[Binding]
public class AccountSteps(IPage page, World world, Session session)
{
    private const string Pronoun = "(?:her|his|their)";

    [Given(@"^(\w+) does not have an account yet$")]
    public void NoAccountYet(string name) => world.User(name);

    [Given(@"^(\w+) has an account$")]
    public Task HasAnAccount(string name) => session.EnsureAccountAsync(name);

    [Given(@"^(\w+) is signed in$")]
    public Task IsSignedIn(string name) => session.SignInAsAsync(name);

    [When(@"^(\w+) creates an account$")]
    public async Task CreatesAnAccount(string name)
    {
        await new RegisterPage(page).RegisterAsync(world.User(name));
        world.Registered.Add(name);
        world.SignedIn = name;
    }

    [When(@"^(\w+) tries to create an account with (\w+)'s username$")]
    public async Task TriesToRegisterWithSomeoneElsesUsername(string name, string other)
    {
        var me = world.User(name);
        var register = await new RegisterPage(page).OpenAsync();
        await register.SubmitAsync(world.User(other).Username, me.Email, me.Password);
    }

    [When(@"^(\w+) signs in$")]
    public async Task SignsIn(string name)
    {
        await new LoginPage(page).LogInAsync(world.User(name));
        world.SignedIn = name;
    }

    [When(@"^someone signs in with (.+)$")]
    public async Task SomeoneSignsInWith(string details)
    {
        var login = await new LoginPage(page).OpenAsync();
        var match = Regex.Match(details, @"^(\w+)'s username and a wrong password$");
        if (match.Success)
            await login.SubmitAsync(world.User(match.Groups[1].Value).Username, "WrongPassw0rd");
        else if (details == "a username that does not exist")
            await login.SubmitAsync(TestUser.FreshName("nobody"), TestUser.DefaultPassword);
        else
            throw new PendingStepException($"Unknown sign-in details: {details}");
    }

    [Then(@"^(\w+) is signed in and sees " + Pronoun + " overview$")]
    public async Task SeesOverview(string name)
    {
        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/$"));
        await Assertions.Expect(new OverviewPage(page).Greeting).ToHaveTextAsync($"Welcome, {world.User(name).Username}");
    }

    [Then(@"^(\w+) does not have an account$")]
    public async Task HasNoAccount(string name)
    {
        var login = await new LoginPage(page).OpenAsync();
        await login.SubmitAsync(world.User(name).Username, world.User(name).Password);
        await Assertions.Expect(login.ErrorMessage).ToHaveTextAsync("Invalid Username or Password");
    }

    [Then(@"^they are not signed in$")]
    public Task NotSignedIn() => Assertions.Expect(page).ToHaveURLAsync(new Regex("/login"));

    [When(@"^(\w+) changes " + Pronoun + " username to an unused one$")]
    public async Task ChangesUsername(string name)
    {
        var newName = TestUser.FreshName(name.ToLowerInvariant());
        var profile = new ProfilePage(page);
        await profile.ChangeUsernameAsync(newName);
        await profile.WaitForSavedAsync();
        world.Users[name] = world.User(name) with { Username = newName };
    }

    [When(@"^(\w+) changes " + Pronoun + @" username to (\w+)'s username$")]
    public Task ChangesUsernameToSomeoneElses(string name, string other) =>
        new ProfilePage(page).ChangeUsernameAsync(world.User(other).Username);

    [Then(@"^(\w+) is greeted by " + Pronoun + " new username$")]
    public async Task GreetedByNewUsername(string name)
    {
        var overview = await new OverviewPage(page).OpenAsync();
        await Assertions.Expect(overview.Greeting).ToHaveTextAsync($"Welcome, {world.User(name).Username}");
    }

    [Then(@"^(\w+)'s username is unchanged$")]
    public async Task UsernameUnchanged(string name)
    {
        var profile = await new ProfilePage(page).OpenAsync();
        await Assertions.Expect(profile.ValueOf("Username")).ToHaveTextAsync(world.User(name).Username);
    }

    [When(@"^(\w+) changes " + Pronoun + @" password to ""(.*)""$")]
    public async Task ChangesPassword(string name, string newPassword)
    {
        var profile = new ProfilePage(page);
        await profile.ChangePasswordAsync(newPassword);
        await profile.WaitForSavedAsync();
        world.Before["password"] = world.User(name).Password;
        world.Users[name] = world.User(name) with { Password = newPassword };
    }

    [Then(@"^signing in as (\w+) with " + Pronoun + " old password is refused$")]
    public async Task OldPasswordRefused(string name)
    {
        await session.SignOutAsync();
        var login = await new LoginPage(page).OpenAsync();
        await login.SubmitAsync(world.User(name).Username, world.Before["password"]);
        await Assertions.Expect(login.ErrorMessage).ToHaveTextAsync("Invalid Username or Password");
    }

    [Then(@"^signing in as (\w+) with ""(.*)"" succeeds$")]
    public async Task NewPasswordWorks(string name, string password)
    {
        await session.SignOutAsync();
        var overview = await new LoginPage(page).LogInAsync(world.User(name), password);
        world.SignedIn = name;
        await Assertions.Expect(overview.Greeting).ToHaveTextAsync($"Welcome, {world.User(name).Username}");
    }

    [When(@"^(\w+) changes " + Pronoun + " email address to an unused one$")]
    public async Task ChangesEmail(string name)
    {
        var newEmail = $"{TestUser.FreshName(name.ToLowerInvariant())}@example.test";
        var profile = new ProfilePage(page);
        await profile.ChangeEmailAsync(newEmail);
        await profile.WaitForSavedAsync();
        world.Users[name] = world.User(name) with { Email = newEmail };
    }

    [Then(@"^(\w+)'s profile shows " + Pronoun + " new email address$")]
    public async Task ProfileShowsEmail(string name)
    {
        var profile = await new ProfilePage(page).OpenAsync();
        await Assertions.Expect(profile.ValueOf("Email")).ToHaveTextAsync(world.User(name).Email);
    }
}
