namespace TimeCrunch.SystemTests;

// 
// System tests for goals (REQ013-REQ016), from draft cases ST-17 to ST-19, plus ST-22 for
// REQ014/REQ015, which the drafts did not cover.
// 
[TestFixture]
[Category("System")]
public class GoalSystemTests : SystemTest
{
    [SetUp]
    public async Task SignInAsync() => await SignedInNewUserAsync("goals");

    [Test, Property("ID", "ST-17"), Category("REQ013")]
    public async Task QuantitativeGoalShowsNumericProgressAsAPercentOfTheTarget()
    {
        var goals = await Goals.OpenAsync();
        await goals.CreateQuantitativeGoalAsync("Read 10 books", target: 10);
        var details = await goals.OpenGoalAsync("Read 10 books");

        await details.UpdateProgressAsync(4);

        await Expect(details.TargetProgressText).ToHaveTextAsync("4 of 10 (40%)");
    }

    [Test, Property("ID", "ST-18"), Category("REQ016")]
    public async Task GoalTaskProgressCountsCompletedAttachedTasks()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Chapter 1", Today);
        await tasks.CreateTaskAsync("Chapter 2", Today.AddDays(1));
        var goals = await Goals.OpenAsync();
        await goals.CreateQualitativeGoalAsync("Finish the book");
        var details = await goals.OpenGoalAsync("Finish the book");
        await details.AttachTasksAsync("Chapter 1", "Chapter 2");
        await Expect(details.TaskProgressText).ToHaveTextAsync("0 of 2 tasks completed (0%)");

        await (await Tasks.OpenAsync()).SetStatusAsync("Chapter 1", "Completed");

        details = await (await Goals.OpenAsync()).OpenGoalAsync("Finish the book");
        await Expect(details.TaskProgressText).ToHaveTextAsync("1 of 2 tasks completed (50%)");
        Assert.That(await details.AttachedTaskTitlesAsync(), Is.EquivalentTo(new[] { "Chapter 1", "Chapter 2" }));
    }

    [Test, Property("ID", "ST-22"), Category("REQ014")]
    public async Task EditGoalDialogIsPrefilledAndSavesTheNewTitle()
    {
        var goals = await Goals.OpenAsync();
        await goals.CreateQualitativeGoalAsync("Learn guitar", "basic chords");

        var dialog = await goals.OpenEditDialogAsync("Learn guitar");
        await Expect(dialog.TitleField).ToHaveValueAsync("Learn guitar");
        await dialog.FillAsync("Learn piano");
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();

        await goals.OpenAsync();
        await Expect(goals.GoalLink("Learn piano")).ToBeVisibleAsync();
        await Expect(goals.GoalLink("Learn guitar")).ToHaveCountAsync(0);
    }}
