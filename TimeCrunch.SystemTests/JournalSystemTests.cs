namespace TimeCrunch.SystemTests;

// System tests for the journal (REQ017, REQ018), derived from the PID use cases.
[TestFixture]
[Category("System")]
public class JournalSystemTests : SystemTest
{
    [SetUp]
    public async Task SignInAsync() => await SignedInNewUserAsync("journal");

    [Test, Property("ID", "ST-26"), Category("REQ017")]
    public async Task SavedEntryAppearsOnTheJournalDashboard()
    {
        var journal = await new JournalPage(Page).OpenAsync();
        await Expect(journal.EmptyMessage).ToBeVisibleAsync();

        await journal.WriteEntryAsync("A productive Monday", "Finished the V&V plan draft.");

        await Expect(journal.Alert).ToHaveTextAsync("Journal entry saved.");
        await Expect(journal.EntryLink("A productive Monday")).ToBeVisibleAsync();
    }

    [Test, Property("ID", "ST-28"), Category("REQ018")]
    public async Task EntriesAreListedNewestFirstAndOpenWithTitleDateAndContent()
    {
        var journal = await new JournalPage(Page).OpenAsync();
        await journal.WriteEntryAsync("First entry", "Line one\nLine two");
        await journal.WriteEntryAsync("Second entry", "Later thoughts");
        Assert.That(await journal.EntryTitlesInOrderAsync(), Is.EqualTo(new[] { "Second entry", "First entry" }));

        var entry = await journal.OpenEntryAsync("First entry");

        await Expect(entry.Heading).ToHaveTextAsync("First entry");
        await Expect(entry.WrittenOn).ToContainTextAsync(DateTime.Today.ToString("MMM d, yyyy"));
        await Expect(entry.Content).ToHaveTextAsync("Line one\nLine two");

        journal = await entry.BackAsync();
        await Expect(journal.EntryLink("Second entry")).ToBeVisibleAsync();
    }

    [Test, Property("ID", "ST-29"), Category("REQ018"), Category("Security")]
    public async Task OpeningAnotherUsersEntryShowsCouldNotBeRetrievedAndRevealsNothing()
    {
        var journal = await new JournalPage(Page).OpenAsync();
        await journal.WriteEntryAsync("Owner private thoughts", "secret");
        var entryId = (await journal.OpenEntryAsync("Owner private thoughts")).EntryId;
        await Shell.LogOutAsync();
        await SignedInNewUserAsync("snoop");

        await Page.GotoAsync($"journal/{entryId}");

        await Expect(Page).ToHaveURLAsync(new Regex(@"/journal\?error=notfound"));
        await Expect(new JournalPage(Page).Alert).ToHaveTextAsync("Journal entry could not be retrieved.");
        await Expect(Page.GetByText("Owner private thoughts")).ToHaveCountAsync(0);
        await Expect(Page.GetByText("secret", new() { Exact = true })).ToHaveCountAsync(0);
    }
}
