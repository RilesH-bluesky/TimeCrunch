using Reqnroll.BoDi;

namespace TimeCrunch.AcceptanceTests.Support;

// 
// One app and one browser for the whole run; a fresh browser context (no cookies or storage)
// and a fresh <see cref="World"/> for every scenario, so nothing leaks between scenarios.
// The app runs on its own port (5198) and database, separate from the system suite.
// 
[Binding]
public class Hooks(IObjectContainer container, ScenarioContext scenario)
{
    private static AppServer _server = null!;
    private static IPlaywright _playwright = null!;
    private static IBrowser _browser = null!;

    private IBrowserContext? _context;

    [BeforeTestRun]
    public static async Task StartAsync()
    {
        BrowserInstaller.EnsureChromium();
        _server = await AppServer.StartAsync(port: 5198, suiteName: "acceptance");
        _playwright = await Playwright.CreateAsync();
        var headed = Environment.GetEnvironmentVariable("HEADED") == "1";
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = !headed, SlowMo = headed ? 250 : 0 });
    }

    [BeforeScenario(Order = 0)]
    public async Task OpenBrowserContextAsync()
    {
        _context = await _browser.NewContextAsync(new()
        {
            BaseURL = _server.BaseUrl.ToString(),
            Locale = "en-US",
            TimezoneId = "America/New_York",
            ViewportSize = new() { Width = 1366, Height = 900 }
        });
        _context.SetDefaultTimeout(15_000);
        Assertions.SetDefaultExpectTimeout(10_000);

        container.RegisterInstanceAs(await _context.NewPageAsync());
    }

    // On failure, saves a full-page screenshot before the browser context is closed.
    [AfterScenario(Order = 0)]
    public async Task ScreenshotOnFailureAsync()
    {
        if (scenario.TestError is null) return;

        var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");
        Directory.CreateDirectory(folder);
        var name = string.Concat(scenario.ScenarioInfo.Title.Select(c => char.IsLetterOrDigit(c) ? c : '_'));
        var file = Path.Combine(folder, $"{name}.png");
        await container.Resolve<IPage>().ScreenshotAsync(new() { Path = file, FullPage = true });
        TestContext.AddTestAttachment(file);
    }

    [AfterScenario(Order = 100)]
    public async Task CloseBrowserContextAsync()
    {
        if (_context is not null) await _context.CloseAsync();
    }

    [AfterTestRun]
    public static async Task StopAsync()
    {
        if (_browser is not null) await _browser.CloseAsync();
        _playwright?.Dispose();
        if (_server is not null) await _server.DisposeAsync();
    }
}
