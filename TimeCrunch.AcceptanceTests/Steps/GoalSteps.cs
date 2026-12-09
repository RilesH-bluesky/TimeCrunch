namespace TimeCrunch.AcceptanceTests.Steps;

// Steps about goals and their progress (REQ013-REQ016).
[Binding]
public class GoalSteps(IPage page, World world, Session session)
{
    private const string Pronoun = "(?:her|his|their)";

    private GoalsPage Goals => new(page);

    // ---- Given ----

    [Given(@"^(\w+) has a qualitative goal ""(.*)""$")]
    public async Task HasAQualitativeGoal(string name, string goal)
    {
        await session.SignInAsAsync(name);
        var goals = await Goals.OpenAsync();
        await goals.CreateQualitativeGoalAsync(goal);
        await RememberIdAsync(goal);
    }

    [Given(@"^(\w+) has a quantitative goal ""(.*)"" with a target of (\d+) and progress of (\d+)$")]
    public async Task HasAQuantitativeGoal(string name, string goal, int target, int progress)
    {
        await session.SignInAsAsync(name);
        var goals = await Goals.OpenAsync();
        var dialog = await goals.OpenCreateDialogAsync();
        await dialog.FillAsync(goal);
        await dialog.MakeQuantitativeAsync(target, progress);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
        await RememberIdAsync(goal);
    }

    [Given(@"^""(.*)"" has the tasks (.+)$")]
    public async Task GoalHasTasks(string goal, string quotedTitles)
    {
        var titles = Regex.Matches(quotedTitles, "\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
        var tasks = await new TasksPage(page).OpenAsync();
        for (var i = 0; i < titles.Length; i++)
        {
            await tasks.CreateTaskAsync(titles[i], DateOnly.FromDateTime(DateTime.Today).AddDays(i));
        }

        var details = await (await Goals.OpenAsync()).OpenGoalAsync(goal);
        await details.AttachTasksAsync(titles);
    }

    private async Task RememberIdAsync(string goal)
    {
        var details = await (await Goals.OpenAsync()).OpenGoalAsync(goal);
        world.GoalIds[goal] = details.GoalId;
    }

    // ---- When ----

    [When(@"^(\w+) creates a qualitative goal ""(.*)""$")]
    public async Task CreatesAQualitativeGoal(string name, string goal) =>
        await (await Goals.OpenAsync()).CreateQualitativeGoalAsync(goal);

    [When(@"^(\w+) creates a quantitative goal ""(.*)"" with a target of (\d+)$")]
    public async Task CreatesAQuantitativeGoal(string name, string goal, int target)
    {
        var dialog = await (await Goals.OpenAsync()).OpenCreateDialogAsync();
        await dialog.FillAsync(goal);
        await dialog.MakeQuantitativeAsync(target);
        await dialog.SubmitAsync();
        if (target > 0) await dialog.WaitClosedAsync(); // a refused goal keeps the dialog open
    }

    [When(@"^(\w+) opens the goal ""(.*)""$")]
    public async Task OpensTheGoal(string name, string goal) =>
        await (await Goals.OpenAsync()).OpenGoalAsync(goal);

    [When(@"^(\w+) marks the goal ""(.*)"" as (.+)$")]
    public async Task MarksGoalAs(string name, string goal, string status) =>
        await (await Goals.OpenAsync()).SetStatusAsync(goal, status);

    [When(@"^(\w+) renames the goal ""(.*)"" to ""(.*)""$")]
    public async Task RenamesGoal(string name, string oldName, string newName)
    {
        var dialog = await (await Goals.OpenAsync()).OpenEditDialogAsync(oldName);
        await dialog.FillAsync(newName);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
    }

    // ---- Then ----

    [Then(@"^(\w+)'s goals include ""([^""]*)""$")]
    public async Task GoalsInclude(string name, string goal) =>
        await Assertions.Expect((await Goals.OpenAsync()).GoalLink(goal)).ToBeVisibleAsync();

    [Then(@"^(\w+)'s goals include ""(.*)"" at ""(.*)""$")]
    public async Task GoalsIncludeAtProgress(string name, string goal, string progress)
    {
        var goals = await Goals.OpenAsync();
        await Assertions.Expect(goals.Card(goal)).ToContainTextAsync(progress);
    }

    [Then(@"^(\w+)'s goals do not include ""([^""]*)""$")]
    public async Task GoalsDoNotInclude(string name, string goal) =>
        await Assertions.Expect((await Goals.OpenAsync()).GoalLink(goal)).ToHaveCountAsync(0);

    [Then(@"^the task progress reads ""(.*)""$")]
    public Task TaskProgressReads(string text) =>
        Assertions.Expect(new GoalDetailsPage(page).TaskProgressText).ToHaveTextAsync(text);

    [Then(@"^the target progress reads ""(.*)""$")]
    public Task TargetProgressReads(string text) =>
        Assertions.Expect(new GoalDetailsPage(page).TargetProgressText).ToHaveTextAsync(text);

    [Then(@"^" + Pronoun + " goals are listed in this order:$")]
    public async Task GoalsListedInOrder(DataTable table)
    {
        var names = await (await Goals.OpenAsync()).GoalNamesInOrderAsync();
        Assert.That(names, Is.EqualTo(table.Rows.Select(r => r["name"]).ToArray()));
    }
}
