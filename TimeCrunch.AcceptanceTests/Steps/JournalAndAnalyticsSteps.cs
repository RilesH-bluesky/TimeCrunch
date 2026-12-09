using System.Diagnostics;

namespace TimeCrunch.AcceptanceTests.Steps;

// Steps for the journal (REQ017, REQ018) and the Analytics Board (REQ019, REQ020).
[Binding]
public class JournalAndAnalyticsSteps(IPage page, World world, Session session)
{
    private const string Pronoun = "(?:her|his|their)";

    private JournalPage Journal => new(page);
    private AnalyticsPage Analytics => new(page);

    private TimeSpan _analyticsLoadTime;
    private string _exportedFile = "";

    // ---- journal ----

    [Given(@"^(\w+) has a journal entry ""(.*)"" saying ""(.*)""$")]
    public async Task HasAJournalEntry(string name, string title, string content)
    {
        await session.SignInAsAsync(name);
        var journal = await Journal.OpenAsync();
        await journal.WriteEntryAsync(title, content);
        world.JournalIds[title] = (await journal.OpenEntryAsync(title)).EntryId;
    }

    [When(@"^(\w+) writes a journal entry ""(.*)"" saying ""(.*)""$")]
    public async Task WritesAJournalEntry(string name, string title, string content) =>
        await (await Journal.OpenAsync()).WriteEntryAsync(title, content);

    [When(@"^(\w+) writes a journal entry with no title saying ""(.*)""$")]
    public async Task WritesAnEntryWithoutTitle(string name, string content)
    {
        var form = await (await Journal.OpenAsync()).StartNewEntryAsync();
        await form.FillAsync(title: null, content);
        await form.SaveAsync();
    }

    [When(@"^(\w+) opens " + Pronoun + @" journal entry ""(.*)""$")]
    public async Task OpensJournalEntry(string name, string title) =>
        await (await Journal.OpenAsync()).OpenEntryAsync(title);

    [When(@"^(\w+) looks at " + Pronoun + " journal$")]
    public async Task LooksAtJournal(string name) => await Journal.OpenAsync();

    [When(@"^(\w+) opens the address of (\w+)'s journal entry ""(.*)""$")]
    public async Task OpensSomeoneElsesEntry(string name, string owner, string title)
    {
        await page.GotoAsync($"journal/{world.JournalIds[title]}");
        await Journal.WaitForInteractiveAsync();
    }

    [Then(@"^(\w+)'s journal lists ""(.*)""$")]
    public async Task JournalLists(string name, string title) =>
        await Assertions.Expect((await Journal.OpenAsync()).EntryLink(title)).ToBeVisibleAsync();

    [Then(@"^(\w+)'s journal is empty$")]
    public async Task JournalIsEmpty(string name) =>
        await Assertions.Expect((await Journal.OpenAsync()).EmptyMessage).ToBeVisibleAsync();

    [Then(@"^(?:she|he|they) sees? the title ""(.*)"", today's date and ""(.*)""$")]
    public async Task SeesTheEntry(string title, string content)
    {
        var entry = new JournalEntryPage(page);
        await Assertions.Expect(entry.Heading).ToHaveTextAsync(title);
        await Assertions.Expect(entry.WrittenOn).ToContainTextAsync(DateTime.Today.ToString("MMM d, yyyy"));
        await Assertions.Expect(entry.Content).ToHaveTextAsync(content);
    }

    [Then(@"^" + Pronoun + " journal entries are listed in this order:$")]
    public async Task EntriesListedInOrder(DataTable table)
    {
        var titles = await Journal.EntryTitlesInOrderAsync();
        Assert.That(titles, Is.EqualTo(table.Rows.Select(r => r["title"]).ToArray()));
    }

    // ---- analytics ----

    [When(@"^(\w+) views " + Pronoun + " analytics$")]
    public async Task ViewsAnalytics(string name)
    {
        var analytics = Analytics;
        var clock = Stopwatch.StartNew();
        await page.GotoAsync("analytics");
        await analytics.Metric("Open tasks").Or(analytics.NoDataMessage).First.WaitForAsync();
        _analyticsLoadTime = clock.Elapsed;
    }

    [When(@"^(\w+) exports " + Pronoun + @" analytics for the last (\d+) days$")]
    public async Task ExportsAnalytics(string name, int days)
    {
        var analytics = await Analytics.OpenAsync();
        await analytics.SelectPeriodAsync(days);
        (_, _exportedFile) = await analytics.ExportAsync();
    }

    [Then(@"^" + Pronoun + " analytics show:$")]
    public async Task AnalyticsShow(DataTable table)
    {
        foreach (var row in table.Rows)
        {
            await Assertions.Expect(Analytics.Metric(row["measure"])).ToHaveTextAsync(row["value"]);
        }
    }

    [Then(@"^the exported file contains ""(.*)""$")]
    public void ExportedFileContains(string text) =>
        Assert.That(_exportedFile.ReplaceLineEndings("\n"), Does.Contain(text));

    [Then(@"^the board appeared within (\d+) seconds$")]
    public void BoardAppearedWithin(int seconds)
    {
        TestContext.Out.WriteLine($"Analytics board appeared after {_analyticsLoadTime.TotalMilliseconds:0} ms");
        Assert.That(_analyticsLoadTime, Is.LessThan(TimeSpan.FromSeconds(seconds)));
    }
}
