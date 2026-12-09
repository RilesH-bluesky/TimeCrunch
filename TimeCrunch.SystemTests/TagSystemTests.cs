namespace TimeCrunch.SystemTests;

// System tests for tags (REQ010, REQ011) and tag filtering (Glossary 13.7), ST-15 and ST-16.
[TestFixture]
[Category("System")]
public class TagSystemTests : SystemTest
{
    [SetUp]
    public async Task SignInAsync() => await SignedInNewUserAsync("tags");

    [Test, Property("ID", "ST-15"), Category("REQ010"), Category("REQ011")]
    public async Task TagCreatedInTheTaskDialogIsAttachedThenRemovedButStillExists()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Gym session", Today);

        var picker = await tasks.OpenTagsAsync("Gym session");
        await picker.CreateTagAsync("Health");
        await Expect(picker.Checkbox("Health")).ToBeCheckedAsync();
        await picker.DoneAsync();
        await Expect(tasks.TagChips("Gym session")).ToHaveTextAsync(new[] { "Health" });

        picker = await tasks.OpenTagsAsync("Gym session");
        await picker.SetTagAsync("Health", attached: false);
        await picker.DoneAsync();
        await Expect(tasks.TagChips("Gym session")).ToHaveCountAsync(0);

        // State: the tag itself still exists and can be reused.
        picker = await tasks.OpenTagsAsync("Gym session");
        await Expect(picker.Checkbox("Health")).Not.ToBeCheckedAsync();
        await picker.DoneAsync();
    }

    [Test, Property("ID", "ST-16"), Category("REQ011"), Category("Glossary-13.7")]
    public async Task FilteringByATagShowsOnlyTasksWithThatTag()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Tagged task", Today);
        await tasks.CreateTaskAsync("Untagged task", Today.AddDays(1));
        var picker = await tasks.OpenTagsAsync("Tagged task");
        await picker.CreateTagAsync("Work");
        await picker.DoneAsync();

        await tasks.FilterByTagAsync("Work");

        await Expect(tasks.Titles).ToHaveTextAsync(new[] { "Tagged task" });
    }
}
