namespace TimeCrunch.SystemTests;

// 
// Runs once for the whole system test run: installs the browser if needed and starts the real
// app (own port, own fresh database). Port 5199 keeps clear of the normal dev port 5102.
// 
[SetUpFixture]
public class SystemTestEnvironment
{
    public static AppServer Server { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        BrowserInstaller.EnsureChromium();
        Server = await AppServer.StartAsync(port: 5199, suiteName: "system");
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (Server is not null) await Server.DisposeAsync();
    }
}

// 
// Base class for every system test. Playwright's PageTest gives each test a brand-new browser
// context (no cookies or storage carried over), which, with each test creating its own user,
// keeps tests independent of order.
// 
public abstract class SystemTest : Microsoft.Playwright.NUnit.PageTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = SystemTestEnvironment.Server.BaseUrl.ToString(),
        Locale = "en-US",
        TimezoneId = "America/New_York",
        ViewportSize = new() { Width = 1366, Height = 900 }
    };

    [SetUp]
    public void UseLongerTimeouts()
    {
        // Blazor Server round-trips are quick, but the first page of a run compiles views.
        Context.SetDefaultTimeout(15_000);
        Microsoft.Playwright.Assertions.SetDefaultExpectTimeout(10_000);
    }

    // 
    // On failure, saves a full-page screenshot and attaches it to the test result (visible in
    // Test Explorer and the .trx), so a failure can be diagnosed without re-running it.
    // Runs before PageTest closes the browser context.
    // 
    [TearDown]
    public async Task ScreenshotOnFailureAsync()
    {
        if (TestContext.CurrentContext.Result.Outcome.Status != NUnit.Framework.Interfaces.TestStatus.Failed) return;

        var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"{Safe(TestContext.CurrentContext.Test.Name)}.png");
        await Page.ScreenshotAsync(new() { Path = file, FullPage = true });
        TestContext.AddTestAttachment(file);
    }

    internal static string Safe(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c is '"' or ' ' ? '_' : c));

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // Registers a brand-new account through the UI and leaves it signed in.
    protected async Task<TestUser> SignedInNewUserAsync(string hint = "user")
    {
        var user = TestUser.Create(hint);
        await new RegisterPage(Page).RegisterAsync(user);
        return user;
    }

    protected TasksPage Tasks => new(Page);
    protected GoalsPage Goals => new(Page);
    protected AppShell Shell => new(Page);
}
