namespace TimeCrunch.AcceptanceTests.Steps;

// Steps about tasks, ranking and the overview (REQ006-REQ009, REQ012).
[Binding]
public class TaskSteps(IPage page, World world, Session session)
{
    private const string Pronoun = "(?:her|his|their)";
    private const string Due = "(" + Days.Pattern + ")";

    private TasksPage Tasks => new(page);

    // ---- Given: arranging tasks through the app itself ----

    [Given(@"^(\w+) has a task ""(.*)"" due " + Due + "$")]
    public async Task HasATask(string name, string title, string due)
    {
        await session.SignInAsAsync(name);
        await (await Tasks.OpenAsync()).CreateTaskAsync(title, Days.Parse(due));
    }

    [Given(@"^(\w+) has a completed task ""(.*)"" due " + Due + "$")]
    public async Task HasACompletedTask(string name, string title, string due)
    {
        await HasATask(name, title, due);
        await Tasks.SetStatusAsync(title, "Completed");
    }

    [Given(@"^(\w+) has these tasks:$")]
    public async Task HasTheseTasks(string name, DataTable table)
    {
        await session.SignInAsAsync(name);
        var tasks = await Tasks.OpenAsync();
        foreach (var row in table.Rows)
        {
            await tasks.CreateTaskAsync(row["title"], Days.Parse(row["due"]));
            if (!string.IsNullOrWhiteSpace(row["priority"])) await tasks.SetPriorityAsync(row["title"], row["priority"]);
            if (!string.IsNullOrWhiteSpace(row["difficulty"])) await tasks.SetDifficultyAsync(row["title"], row["difficulty"]);
        }
    }

    [Given(@"^(\w+) has (\d+) open tasks due on each of the next \d+ days$")]
    public async Task HasOpenTasksOnConsecutiveDays(string name, int count)
    {
        await session.SignInAsAsync(name);
        var tasks = await Tasks.OpenAsync();
        for (var i = count; i >= 1; i--) // created latest-first, so creation order is not the answer
        {
            await tasks.CreateTaskAsync($"Task {i}", DateOnly.FromDateTime(DateTime.Today).AddDays(i));
        }
    }

    [Given(@"^(\w+) has completed ""(.*)""$")]
    public async Task HasCompleted(string name, string title)
    {
        await session.SignInAsAsync(name);
        await (await Tasks.OpenAsync()).SetStatusAsync(title, "Completed");
    }

    // ---- When ----

    [When(@"^(\w+) creates a task ""(.*)"" due " + Due + "$")]
    public async Task CreatesATask(string name, string title, string due) =>
        await (await Tasks.OpenAsync()).CreateTaskAsync(title, Days.Parse(due));

    [When(@"^(\w+) creates a task ""(.*)"" with no due date$")]
    public async Task CreatesATaskWithoutDueDate(string name, string title)
    {
        var dialog = await (await Tasks.OpenAsync()).OpenCreateDialogAsync();
        await dialog.FillAsync(title, due: null);
        await dialog.SubmitAsync();
    }

    [When(@"^(\w+) renames the task ""(.*)"" to ""(.*)""$")]
    public async Task RenamesTask(string name, string oldTitle, string newTitle)
    {
        var dialog = await (await Tasks.OpenAsync()).OpenEditDialogAsync(oldTitle);
        await dialog.FillAsync(newTitle, due: null);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
    }

    [When(@"^(\w+) sets the (status|priority|difficulty) of ""(.*)"" to ""(.*)""$")]
    public async Task SetsField(string name, string field, string title, string value)
    {
        var tasks = await Tasks.OpenAsync();
        await (field switch
        {
            "status" => tasks.SetStatusAsync(title, value),
            "priority" => tasks.SetPriorityAsync(title, value),
            _ => tasks.SetDifficultyAsync(title, value)
        });
    }

    [When(@"^(\w+) marks ""(.*)"" as (.+)$")]
    public async Task MarksAs(string name, string title, string status) =>
        await (await Tasks.OpenAsync()).SetStatusAsync(title, status);

    [When(@"^(\w+) looks at " + Pronoun + " tasks$")]
    public async Task LooksAtTasks(string name) => await Tasks.OpenAsync();

    [When(@"^(\w+) looks at " + Pronoun + " overview$")]
    public async Task LooksAtOverview(string name) => await new OverviewPage(page).OpenAsync();

    [When(@"^(\w+) deletes ""(.*)"" and confirms$")]
    public async Task DeletesAndConfirms(string name, string title) =>
        await (await Tasks.OpenAsync()).DeleteTaskAsync(title, confirm: true);

    [When(@"^(\w+) deletes ""(.*)"" but cancels$")]
    public async Task DeletesButCancels(string name, string title) =>
        await (await Tasks.OpenAsync()).DeleteTaskAsync(title, confirm: false);

    // ---- Then ----

    [Then(@"^(\w+)'s task list shows ""(.*)"" due " + Due + "$")]
    public async Task TaskListShows(string name, string title, string due)
    {
        var tasks = await Tasks.OpenAsync();
        await Assertions.Expect(tasks.Row(title)).ToBeVisibleAsync();
        await Assertions.Expect(tasks.DueDateOf(title)).ToContainTextAsync(Days.Parse(due).ToString("MMM d, yyyy"));
    }

    [Then(@"^(\w+) has no tasks$")]
    public async Task HasNoTasks(string name) =>
        await Assertions.Expect((await Tasks.OpenAsync()).EmptyMessage).ToBeVisibleAsync();

    [Then(@"^(\w+) does not have the task ""(.*)""$")]
    public async Task DoesNotHaveTask(string name, string title) =>
        await Assertions.Expect((await Tasks.OpenAsync()).Row(title)).ToHaveCountAsync(0);

    [Then(@"^(\w+) still has the task ""(.*)""$")]
    public async Task StillHasTask(string name, string title) =>
        await Assertions.Expect((await Tasks.OpenAsync()).Row(title)).ToBeVisibleAsync();

    [Then(@"^the (status|priority|difficulty) of ""(.*)"" is still ""(.*)"" when (\w+) comes back later$")]
    public async Task FieldIsKept(string field, string title, string value, string name)
    {
        var tasks = await Tasks.OpenAsync(); // a fresh page load, so the value comes from the database
        var select = field switch
        {
            "status" => tasks.StatusSelect(title),
            "priority" => tasks.PrioritySelect(title),
            _ => tasks.DifficultySelect(title)
        };
        await Assertions.Expect(select.Locator("option:checked")).ToHaveTextAsync(value);
    }

    [Then(@"^" + Pronoun + " tasks are listed in this order:$")]
    public async Task TasksListedInOrder(DataTable table) =>
        await Assertions.Expect(Tasks.Titles).ToHaveTextAsync(table.Rows.Select(r => r["title"]).ToArray());

    [Then(@"^" + Pronoun + " overview lists these tasks in this order:$")]
    public async Task OverviewListsInOrder(DataTable table)
    {
        var titles = await new OverviewPage(page).TopTaskTitlesAsync();
        Assert.That(titles, Is.EqualTo(table.Rows.Select(r => r["title"]).ToArray()));
    }
}
