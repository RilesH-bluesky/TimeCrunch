namespace TimeCrunch.SystemTests;

// 
// System tests for tasks (REQ006-REQ009, REQ012) and ranking, from draft cases ST-09 to ST-14
// plus ST-20/ST-21 added for REQ007 and REQ012, which the drafts did not cover.
// Dates are computed from today because the app ranks against the real clock.
// 
[TestFixture]
[Category("System")]
public class TaskSystemTests : SystemTest
{
    [SetUp]
    public async Task SignInAsync() => await SignedInNewUserAsync("tasks");

    [Test, Property("ID", "ST-09"), Category("REQ006")]
    public async Task TaskWithOnlyTitleAndDueDateIsCreatedWithNoPriorityOrDifficulty()
    {
        var tasks = await Tasks.OpenAsync();

        await tasks.CreateTaskAsync("Pay rent", Today.AddDays(3));

        await Expect(tasks.Row("Pay rent")).ToBeVisibleAsync();
        await Expect(tasks.DueDateOf("Pay rent")).ToContainTextAsync(Today.AddDays(3).ToString("MMM d, yyyy"));
        await Expect(tasks.PrioritySelect("Pay rent")).ToHaveValueAsync("");
        await Expect(tasks.DifficultySelect("Pay rent")).ToHaveValueAsync("");
        await Expect(tasks.StatusSelect("Pay rent")).ToHaveValueAsync("NotStarted");
    }

    [Test, Property("ID", "ST-10"), Category("REQ006")]
    public async Task TaskWithoutADueDateIsBlockedWithAMessage()
    {
        var tasks = await Tasks.OpenAsync();
        var dialog = await tasks.OpenCreateDialogAsync();

        await dialog.FillAsync("No date yet", due: null);
        await dialog.SubmitAsync();

        await Expect(dialog.Error("Due Date is required")).ToBeVisibleAsync();
        await dialog.CancelAsync();
        await Expect(tasks.EmptyMessage).ToBeVisibleAsync(); // nothing was saved
    }

    [Test, Property("ID", "ST-11"), Category("REQ008"), Category("REQ009")]
    public async Task StatusAndPriorityChangedFromTheListAreKeptAfterReload()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Study for exam", Today.AddDays(2));

        await tasks.SetStatusAsync("Study for exam", "In Progress");
        await tasks.SetPriorityAsync("Study for exam", "High");
        await tasks.SetDifficultyAsync("Study for exam", "Hard");
        await tasks.ReloadAsync();

        await Expect(tasks.StatusSelect("Study for exam")).ToHaveValueAsync("InProgress");
        await Expect(tasks.PrioritySelect("Study for exam")).ToHaveValueAsync("High");
        await Expect(tasks.DifficultySelect("Study for exam")).ToHaveValueAsync("Hard");
    }

    [Test, Property("ID", "ST-12"), Category("REQ008")]
    public async Task CompletingATaskMovesItBelowOpenTasks()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Due first", Today);
        await tasks.CreateTaskAsync("Due later", Today.AddDays(5));
        Assert.That(await tasks.TitlesInOrderAsync(), Is.EqualTo(new[] { "Due first", "Due later" }));

        await tasks.SetStatusAsync("Due first", "Completed");

        await Expect(tasks.Titles)
            .ToHaveTextAsync(new[] { "Due later", "Due first" });
        await tasks.ReloadAsync();
        Assert.That(await tasks.TitlesInOrderAsync(), Is.EqualTo(new[] { "Due later", "Due first" }));
    }

    [Test, Property("ID", "ST-13"), Category("Ranking")]
    public async Task TasksAreRankedByDueDateThenPriority()
    {
        var tasks = await Tasks.OpenAsync();
        // Created out of order on purpose, so insertion order cannot explain the result.
        await tasks.CreateTaskAsync("Tomorrow plain", Today.AddDays(1));
        await tasks.CreateTaskAsync("Tomorrow high", Today.AddDays(1));
        await tasks.CreateTaskAsync("Today", Today);
        await tasks.SetPriorityAsync("Tomorrow high", "High");

        await Expect(tasks.Titles)
            .ToHaveTextAsync(new[] { "Today", "Tomorrow high", "Tomorrow plain" });
    }

    [Test, Property("ID", "ST-14"), Category("Overview")]
    public async Task OverviewShowsExactlyTheTopFiveOpenTasksInRankOrder()
    {
        var tasks = await Tasks.OpenAsync();
        for (var i = 8; i >= 1; i--) // created latest-first
        {
            await tasks.CreateTaskAsync($"Task {i}", Today.AddDays(i));
        }

        var overview = await new OverviewPage(Page).OpenAsync();

        Assert.That(await overview.TopTaskTitlesAsync(),
            Is.EqualTo(new[] { "Task 1", "Task 2", "Task 3", "Task 4", "Task 5" }));
    }

    [Test, Property("ID", "ST-21"), Category("REQ007")]
    public async Task EditDialogIsPrefilledAndSavedChangesAreShown()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Draft essay", Today.AddDays(4), "first notes");

        var dialog = await tasks.OpenEditDialogAsync("Draft essay");
        await Expect(dialog.TitleField).ToHaveValueAsync("Draft essay");
        await Expect(dialog.DescriptionField).ToHaveValueAsync("first notes");
        await Expect(dialog.DueDateField).ToHaveValueAsync(Today.AddDays(4).ToString("yyyy-MM-dd"));

        await dialog.FillAsync("Final essay", Today.AddDays(6), "ready to submit");
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();

        await tasks.ReloadAsync();
        await Expect(tasks.Row("Draft essay")).ToHaveCountAsync(0);
        await Expect(tasks.DescriptionOf("Final essay")).ToHaveTextAsync("ready to submit");
        await Expect(tasks.DueDateOf("Final essay")).ToContainTextAsync(Today.AddDays(6).ToString("MMM d, yyyy"));
    }

    [Test, Property("ID", "ST-20"), Category("REQ012")]
    public async Task DeletingATaskAsksForConfirmationAndRemovesIt()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Old chore", Today);
        await tasks.CreateTaskAsync("Keep me", Today.AddDays(1));

        await tasks.DeleteTaskAsync("Old chore", confirm: true);

        await Expect(tasks.Row("Old chore")).ToHaveCountAsync(0);
        await tasks.ReloadAsync();
        Assert.That(await tasks.TitlesInOrderAsync(), Is.EqualTo(new[] { "Keep me" }));
    }}
