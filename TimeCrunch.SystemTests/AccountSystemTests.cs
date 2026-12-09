namespace TimeCrunch.SystemTests;

// 
// System tests for accounts (REQ001-REQ005), derived from the use cases in the PID and the
// draft cases ST-01 to ST-08. Each test checks the visible outcome and one piece of state.
// 
[TestFixture]
[Category("System")]
public class AccountSystemTests : SystemTest
{
    [Test, Property("ID", "ST-01"), Category("REQ001")]
    public async Task NewVisitorCanRegisterAndLandsOnOverviewSignedIn()
    {
        var user = TestUser.Create("reg");

        await new RegisterPage(Page).RegisterAsync(user);

        await Expect(Page).ToHaveURLAsync(new Regex(@"/$"));
        await Expect(new OverviewPage(Page).Greeting).ToHaveTextAsync($"Welcome, {user.Username}");
        await Expect(Shell.SignedInName).ToContainTextAsync(user.Username);
    }

    [Test, Property("ID", "ST-02"), Category("REQ001")]
    public async Task RegisteringWithATakenUsernameOrEmailIsRefusedAndCreatesNoAccount()
    {
        var existing = await SignedInNewUserAsync("taken");
        await Shell.LogOutAsync();
        var register = new RegisterPage(Page);

        // Taken username
        var sameName = TestUser.Create("x") with { Username = existing.Username };
        await register.OpenAsync();
        await register.SubmitAsync(sameName.Username, sameName.Email, sameName.Password);
        await Expect(Page).ToHaveURLAsync(new Regex("/register"));
        Assert.That(await register.ErrorsAsync(), Has.Some.Contains("is already taken"));

        // Taken email, with an unused username
        var sameEmail = TestUser.Create("y") with { Email = existing.Email };
        await register.OpenAsync();
        await register.SubmitAsync(sameEmail.Username, sameEmail.Email, sameEmail.Password);
        await Expect(Page).ToHaveURLAsync(new Regex("/register"));
        Assert.That(await register.ErrorsAsync(), Has.Some.Contains("is already taken"));

        // State: the second account was never created, so it cannot sign in.
        var login = await new LoginPage(Page).OpenAsync();
        await login.SubmitAsync(sameEmail.Username, sameEmail.Password);
        await Expect(login.ErrorMessage).ToHaveTextAsync("Invalid Username or Password");
    }

    [TestCase("Pa55w", "at least 8 characters", TestName = "PasswordShorterThan8IsRefused")]
    [Property("ID", "ST-03"), Category("REQ001")]
    public async Task WeakPasswordIsRefusedWithAMessageNamingTheRule(string password, string ruleText)
    {
        var user = TestUser.Create("weak");
        var register = await new RegisterPage(Page).OpenAsync();

        await register.SubmitAsync(user.Username, user.Email, password);

        await Expect(Page).ToHaveURLAsync(new Regex("/register"));
        Assert.That(await register.ErrorsAsync(), Has.Some.Contains(ruleText));
    }

    [Test, Property("ID", "ST-04b"), Category("REQ002")]
    public async Task WrongPasswordShowsTheGenericMessageAndClearsThePassword()
    {
        var user = await SignedInNewUserAsync("wrongpw");
        await Shell.LogOutAsync();

        var login = await new LoginPage(Page).OpenAsync();
        await login.SubmitAsync(user.Username, "WrongPassw0rd");

        await Expect(login.ErrorMessage).ToHaveTextAsync("Invalid Username or Password");
        Assert.That(await login.PasswordFieldValueAsync(), Is.Empty);
        await Expect(Page).ToHaveURLAsync(new Regex("/login"));
    }

    [Test, Property("ID", "ST-06"), Category("REQ003")]
    public async Task ChangingUsernameToAFreeNameIsSavedAndShownInTheHeader()
    {
        await SignedInNewUserAsync("rename");
        var newName = TestUser.FreshName("renamed");
        var profile = new ProfilePage(Page);

        await profile.ChangeUsernameAsync(newName);
        await profile.WaitForSavedAsync();

        await Expect(profile.SuccessMessage).ToHaveTextAsync("Username successfully updated");
        await Expect(profile.ValueOf("Username")).ToHaveTextAsync(newName);
        await Expect(Shell.SignedInName).ToContainTextAsync(newName);
    }

    [Test, Property("ID", "ST-07"), Category("REQ003")]
    public async Task ChangingUsernameToATakenNameIsRefusedAndTheOldNameIsKept()
    {
        var other = await SignedInNewUserAsync("other");
        await Shell.LogOutAsync();
        var me = await SignedInNewUserAsync("me");
        var profile = new ProfilePage(Page);

        await profile.ChangeUsernameAsync(other.Username);

        await Expect(profile.ErrorIn("Username", "This username already exists.")).ToBeVisibleAsync();
        Assert.That(await profile.UsernameFieldValueAsync(), Is.Empty, "REQ003 5.3: the field is cleared");
        await profile.OpenAsync();
        await Expect(profile.ValueOf("Username")).ToHaveTextAsync(me.Username);
    }

    [Test, Property("ID", "ST-08"), Category("REQ004"), Category("REQ005")]
    public async Task ChangedEmailAndPasswordBothTakeEffect()
    {
        var user = await SignedInNewUserAsync("creds");
        var profile = new ProfilePage(Page);
        var newEmail = $"{TestUser.FreshName("mail")}@example.test";
        const string newPassword = "N3wPassword";

        await profile.ChangeEmailAsync(newEmail);
        await profile.WaitForSavedAsync();
        await Expect(profile.SuccessMessage).ToHaveTextAsync("Email successfully updated");

        await profile.ChangePasswordAsync(newPassword);
        await profile.WaitForSavedAsync();
        await Expect(profile.SuccessMessage).ToHaveTextAsync("Password successfully updated");

        // State: sign out and back in with the new password; the profile shows the new email.
        await Shell.LogOutAsync();
        var login = await new LoginPage(Page).OpenAsync();
        await login.SubmitAsync(user.Username, user.Password);
        await Expect(login.ErrorMessage).ToHaveTextAsync("Invalid Username or Password");

        await new LoginPage(Page).LogInAsync(user, newPassword);
        await profile.OpenAsync();
        await Expect(profile.ValueOf("Email")).ToHaveTextAsync(newEmail);
    }
}
