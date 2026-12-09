using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TimeCrunch.UiTesting.Pages;

// The Journal Dashboard (REQ017, REQ018).
public sealed class JournalPage(IPage page) : PageObject(page)
{
    public async Task<JournalPage> OpenAsync()
    {
        await GotoAsync("journal");
        await WaitLoadedAsync();
        return this;
    }

    public Task WaitLoadedAsync() => WaitForLoadingGoneAsync("Loading journal entries");

    public async Task<JournalNewPage> StartNewEntryAsync()
    {
        await Main.GetByRole(AriaRole.Link, new() { Name = "New Journal Entry" }).ClickAsync();
        await Page.WaitForURLAsync("**/journal/new");
        var form = new JournalNewPage(Page);
        await form.TitleField.WaitForAsync();
        return form;
    }

    // Writes and saves an entry, then waits for the dashboard to list it.
    public async Task WriteEntryAsync(string title, string content)
    {
        var form = await StartNewEntryAsync();
        await form.FillAsync(title, content);
        await form.SaveAsync();
        await Page.WaitForURLAsync("**/journal?saved=1");
        await WaitLoadedAsync();
    }

    public ILocator EntryLink(string title) => Main.GetByRole(AriaRole.Link, new() { Name = title, Exact = true });

    public async Task<IReadOnlyList<string>> EntryTitlesInOrderAsync()
    {
        await WaitLoadedAsync();
        return await Main.Locator(".mud-paper .mud-link").AllInnerTextsAsync();
    }

    public ILocator EmptyMessage => Main.GetByText("You have no journal entries yet", new() { Exact = false });

    public ILocator Alert => Main.Locator(".mud-alert");

    public async Task<JournalEntryPage> OpenEntryAsync(string title)
    {
        await EntryLink(title).ClickAsync();
        var entry = new JournalEntryPage(Page);
        await entry.WaitLoadedAsync();
        return entry;
    }
}

// The Create Journal screen.
public sealed class JournalNewPage(IPage page) : PageObject(page)
{
    public ILocator TitleField => Field(Main, "Journal Title");
    public ILocator ContentField => Field(Main, "Journal Content");

    public async Task FillAsync(string? title, string? content)
    {
        if (title is not null) await TitleField.FillAsync(title);
        if (content is not null) await ContentField.FillAsync(content);
    }

    public async Task SaveAsync() => await Button(Main, "Save").ClickAsync();

    public ILocator Error(string text) =>
        Main.Locator(".mud-input-error, .mud-input-helper-text, .mud-alert-message").Filter(new() { HasText = text }).First;
}

// The Journal View screen for one entry.
public sealed class JournalEntryPage(IPage page) : PageObject(page)
{
    public async Task<JournalEntryPage> OpenAsync(int entryId)
    {
        await GotoAsync($"journal/{entryId}");
        return this;
    }

    public async Task WaitLoadedAsync()
    {
        await WaitForInteractiveAsync();
        await Heading.WaitForAsync();
    }

    public int EntryId => int.Parse(Regex.Match(Page.Url, @"journal/(\d+)").Groups[1].Value);

    public ILocator Heading => Main.GetByRole(AriaRole.Heading, new() { Level = 1 });

    public ILocator WrittenOn => Main.GetByText(new Regex("^Written "));

    public ILocator Content => Main.Locator("[data-testid='journal-content']");

    public async Task<JournalPage> BackAsync()
    {
        await Main.GetByRole(AriaRole.Link, new() { Name = "Back", Exact = true }).ClickAsync();
        await Page.WaitForURLAsync(new Regex(@"/journal$"));
        var journal = new JournalPage(Page);
        await journal.WaitLoadedAsync();
        return journal;
    }
}

// The Analytics Board (REQ019) and its export (REQ020).
public sealed class AnalyticsPage(IPage page) : PageObject(page)
{
    public async Task<AnalyticsPage> OpenAsync()
    {
        await GotoAsync("analytics");
        await WaitCalculatedAsync();
        return this;
    }

    // Waits until the "Calculating your analytics" indicator has gone.
    public Task WaitCalculatedAsync() => WaitForLoadingGoneAsync("Calculating your analytics");

    public ILocator Heading => Main.GetByRole(AriaRole.Heading, new() { Level = 1 });

    // The value of one summary card, e.g. Metric("Open tasks").
    public ILocator Metric(string label) => Main.Locator($"[data-metric=\"{label}\"]");

    public ILocator NoDataMessage => Main.GetByText("No data available yet. Complete tasks to populate your analytics board");

    // The bars of the "Tasks completed" chart (one per day, or per week for 90 days).
    public ILocator CompletionBars => Main.Locator(".mud-progress-linear[aria-label$='tasks completed']");

    public ILocator CompletionBar(string label) => Main.Locator($".mud-progress-linear[aria-label^=\"{label}:\"]");

    public async Task SelectPeriodAsync(int days)
    {
        await Main.GetByLabel("Period", new() { Exact = true }).SelectOptionAsync(days.ToString());
        await WaitCalculatedAsync();
        await Metric($"Completed in the last {days} days").WaitForAsync();
    }

    // Selects Export and returns the downloaded file's name and text.
    public async Task<(string FileName, string Content)> ExportAsync()
    {
        var download = await Page.RunAndWaitForDownloadAsync(() => Button(Main, "Export").ClickAsync());
        var path = await download.PathAsync();
        var text = await File.ReadAllTextAsync(path!);
        return (download.SuggestedFilename, text);
    }

    public ILocator ExportButton => Button(Main, "Export");

    public async Task<OverviewPage> BackAsync()
    {
        await Main.GetByRole(AriaRole.Link, new() { Name = "Back to overview" }).ClickAsync();
        await Page.WaitForURLAsync(new Regex(@"/$"));
        return new OverviewPage(Page);
    }
}
