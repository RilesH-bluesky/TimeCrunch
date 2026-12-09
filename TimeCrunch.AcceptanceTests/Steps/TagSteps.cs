namespace TimeCrunch.AcceptanceTests.Steps;

// Steps about tags and filtering (REQ010, REQ011).
[Binding]
public class TagSteps(IPage page, Session session)
{
    private const string Pronoun = "(?:her|his|their)";

    private TasksPage Tasks => new(page);

    // The tags popup left open by the last step, so a Then step can read it.
    private TagPickerDialog? _openPicker;

    [Given(@"^(\w+) has a task ""(.*)"" tagged ""(.*)""$")]
    public async Task HasATaggedTask(string name, string title, string tag)
    {
        await session.SignInAsAsync(name);
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync(title, DateOnly.FromDateTime(DateTime.Today));
        var picker = await tasks.OpenTagsAsync(title);
        if (await picker.Checkbox(tag).CountAsync() == 0)
            await picker.CreateTagAsync(tag); // creating from the task's popup also attaches it
        else
            await picker.SetTagAsync(tag, attached: true);
        await picker.DoneAsync();
    }

    [When(@"^(\w+) creates a tag ""(.*)"" for ""(.*)""$")]
    public async Task CreatesATag(string name, string tag, string title)
    {
        _openPicker = await (await Tasks.OpenAsync()).OpenTagsAsync(title);
        await _openPicker.CreateTagAsync(tag);
    }

    [When(@"^(\w+) tags ""(.*)"" with ""(.*)""$")]
    public async Task TagsTask(string name, string title, string tag)
    {
        var picker = await (await Tasks.OpenAsync()).OpenTagsAsync(title);
        await picker.SetTagAsync(tag, attached: true);
        await picker.DoneAsync();
    }

    [When(@"^(\w+) removes the tag ""(.*)"" from ""(.*)""$")]
    public async Task RemovesTag(string name, string tag, string title)
    {
        var picker = await (await Tasks.OpenAsync()).OpenTagsAsync(title);
        await picker.SetTagAsync(tag, attached: false);
        await picker.DoneAsync();
    }

    [When(@"^(\w+) filters " + Pronoun + @" tasks by the tag ""(.*)""$")]
    public async Task FiltersByTag(string name, string tag) =>
        await (await Tasks.OpenAsync()).FilterByTagAsync(tag);

    [Then(@"^(\w+) has only the tag ""(.*)""$")]
    public async Task HasOnlyTheTag(string name, string tag)
    {
        var picker = _openPicker ?? throw new InvalidOperationException("No tags popup is open.");
        Assert.That(await picker.TagNamesAsync(), Is.EqualTo(new[] { tag }));
    }

    [Then(@"^""(.*)"" shows the tag ""(.*)""$")]
    public async Task ShowsTheTag(string title, string tag) =>
        Assert.That(await (await Tasks.OpenAsync()).TagsOnAsync(title), Does.Contain(tag));

    [Then(@"^""(.*)"" shows no tags$")]
    public async Task ShowsNoTags(string title) =>
        Assert.That(await (await Tasks.OpenAsync()).TagsOnAsync(title), Is.Empty);

    [Then(@"^(\w+) still has the tag ""(.*)""$")]
    public async Task StillHasTheTag(string name, string tag)
    {
        var tasks = await Tasks.OpenAsync();
        var anyTask = (await tasks.TitlesInOrderAsync())[0];
        var picker = await tasks.OpenTagsAsync(anyTask);
        await Assertions.Expect(picker.Checkbox(tag)).ToHaveCountAsync(1);
        await picker.DoneAsync();
    }
}
