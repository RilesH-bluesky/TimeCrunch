using Microsoft.Playwright;

namespace TimeCrunch.UiTesting.Pages;

// The Log in page (REQ002). A static (non-interactive) form, so no circuit wait is needed.
public sealed class LoginPage(IPage page) : PageObject(page)
{
    public async Task<LoginPage> OpenAsync()
    {
        await Page.GotoAsync("login");
        return this;
    }

    // Submits the form. Returns when the browser has either left the login page or shown an error.
    public async Task SubmitAsync(string username, string password)
    {
        await Page.GetByLabel("Username", new() { Exact = true }).FillAsync(username);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await PostFormAsync(Button(Page.Locator("form"), "Login"));
    }

    // Signs in and waits for the Overview page to become interactive.
    public async Task<OverviewPage> LogInAsync(TestUser user, string? password = null)
    {
        await OpenAsync();
        await SubmitAsync(user.Username, password ?? user.Password);
        var overview = new OverviewPage(Page);
        await overview.WaitForInteractiveAsync();
        return overview;
    }

    public ILocator ErrorMessage => Page.GetByRole(AriaRole.Alert);

    public Task<string> PasswordFieldValueAsync() => Page.GetByLabel("Password", new() { Exact = true }).InputValueAsync();
}

// The Create Account page (REQ001).
public sealed class RegisterPage(IPage page) : PageObject(page)
{
    public async Task<RegisterPage> OpenAsync()
    {
        await Page.GotoAsync("register");
        return this;
    }

    public async Task SubmitAsync(string username, string email, string password, string? confirmPassword = null)
    {
        await Page.GetByLabel("Username", new() { Exact = true }).FillAsync(username);
        await Page.GetByLabel("Email", new() { Exact = true }).FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByLabel("Confirm Password", new() { Exact = true }).FillAsync(confirmPassword ?? password);
        await PostFormAsync(Button(Page.Locator("form"), "Create"));
    }

    // Creates the account; the app signs the new user in and shows the Overview.
    public async Task<OverviewPage> RegisterAsync(TestUser user)
    {
        await OpenAsync();
        await SubmitAsync(user.Username, user.Email, user.Password);
        var overview = new OverviewPage(Page);
        await overview.WaitForInteractiveAsync();
        return overview;
    }

    public async Task CancelAsync() => await Page.GetByRole(AriaRole.Link, new() { Name = "Cancel", Exact = true }).ClickAsync();

    // All error texts currently shown on the form (field errors and summary alerts).
    public async Task<IReadOnlyList<string>> ErrorsAsync()
    {
        var errors = Page.Locator("form .text-danger, form .alert-danger");
        return (await errors.AllInnerTextsAsync()).Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
    }
}

// The parts of the main layout every signed-in page has: app bar and navigation drawer.
public sealed class AppShell(IPage page) : PageObject(page)
{
    // The name shown in the top bar for the signed-in user.
    public ILocator SignedInName => Page.GetByRole(AriaRole.Banner);

    public async Task<LoginPage> LogOutAsync()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log out", Exact = true }).ClickAsync();
        await Page.WaitForURLAsync("**/login**");
        return new LoginPage(Page);
    }

    public async Task GoToAsync(string menuItem)
    {
        await Page.Locator(".mud-navmenu").GetByRole(AriaRole.Link, new() { Name = menuItem, Exact = true }).ClickAsync();
    }
}

// Profile (view) and Edit Profile (REQ003-REQ005).
public sealed class ProfilePage(IPage page) : PageObject(page)
{
    public async Task<ProfilePage> OpenAsync()
    {
        await GotoAsync("profile");
        return this;
    }

    public ILocator SuccessMessage => Main.Locator(".mud-alert");

    // The value shown under a caption such as "Username" or "Email".
    public ILocator ValueOf(string caption) =>
        Main.Locator(".mud-typography-caption").Filter(new() { HasTextRegex = Exactly(caption) })
            .Locator("xpath=following-sibling::*[1]");

    private async Task OpenEditAsync() => await GotoAsync("profile/edit");

    private ILocator Section(string heading) =>
        Main.Locator(".mud-paper").Filter(new()
        {
            Has = Page.GetByRole(AriaRole.Heading, new() { Name = heading, Exact = true })
        });

    // Submits a new username. On success the app reissues the cookie and lands on Profile.
    public async Task ChangeUsernameAsync(string newUsername)
    {
        await OpenEditAsync();
        var section = Section("Username");
        await Field(section, "Username").FillAsync(newUsername);
        await Button(section, "Save Changes").ClickAsync();
    }

    public async Task ChangeEmailAsync(string newEmail)
    {
        await OpenEditAsync();
        var section = Section("Email");
        await Field(section, "Email").FillAsync(newEmail);
        await Button(section, "Save Changes").ClickAsync();
    }

    public async Task ChangePasswordAsync(string newPassword, string? confirm = null)
    {
        await OpenEditAsync();
        var section = Section("Password");
        await Field(section, "New password").FillAsync(newPassword);
        await Field(section, "Confirm new password").FillAsync(confirm ?? newPassword);
        await Button(section, "Save Changes").ClickAsync();
    }

    // Waits for the redirect back to Profile after a successful change.
    public async Task WaitForSavedAsync()
    {
        await Page.WaitForURLAsync("**/profile?updated=**");
        await WaitForInteractiveAsync();
    }

    // The validation text shown in one section of Edit Profile.
    public ILocator ErrorIn(string heading, string text) =>
        Section(heading).Locator(".mud-input-error, .mud-input-helper-text, .validation-message")
            .Filter(new() { HasText = text }).First;

    public Task<string> UsernameFieldValueAsync() => Field(Section("Username"), "Username").InputValueAsync();
}
