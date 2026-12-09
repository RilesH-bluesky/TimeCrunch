using Microsoft.Playwright;

namespace TimeCrunch.UiTesting.Pages;

// The Overview page: greeting and the top 5 open tasks.
public sealed class OverviewPage(IPage page) : PageObject(page)
{
    public async Task<OverviewPage> OpenAsync()
    {
        await GotoAsync("");
        return this;
    }

    public ILocator Greeting => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    // Titles of the tasks listed under "Your top 5 tasks", in the order shown.
    public async Task<IReadOnlyList<string>> TopTaskTitlesAsync()
    {
        await Main.GetByRole(AriaRole.Heading, new() { Name = "Your top 5 tasks" }).WaitForAsync();
        await WaitForLoadingGoneAsync("Loading your top tasks");
        return await Main.Locator(".mud-typography-subtitle1").AllInnerTextsAsync();
    }
}

// The Tasks page (REQ006-REQ012): list, quick edits, tags, filters and delete.
public sealed class TasksPage(IPage page) : PageObject(page)
{
    public async Task<TasksPage> OpenAsync()
    {
        await GotoAsync("tasks");
        await WaitForListAsync();
        return this;
    }

    private Task WaitForListAsync() => WaitForLoadingGoneAsync("Loading tasks");

    public async Task ReloadAsync()
    {
        await Page.ReloadAsync();
        await WaitForInteractiveAsync();
        await WaitForListAsync();
    }

    // ---- create / edit ----

    public async Task<TaskDialog> OpenCreateDialogAsync()
    {
        await Button(Main, "Create Task").ClickAsync();
        await Dialog.WaitForAsync();
        return new TaskDialog(Page, Dialog);
    }

    public async Task<TaskDialog> OpenEditDialogAsync(string title)
    {
        await Main.GetByRole(AriaRole.Button, new() { Name = $"Edit {title}", Exact = true }).ClickAsync();
        await Dialog.WaitForAsync();
        var dialog = new TaskDialog(Page, Dialog);
        await dialog.WaitForValuesAsync();
        return dialog;
    }

    // Creates a task through the dialog and waits for it to appear in the list.
    public async Task CreateTaskAsync(string title, DateOnly due, string? description = null)
    {
        var dialog = await OpenCreateDialogAsync();
        await dialog.FillAsync(title, due, description);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
        await Row(title).WaitForAsync();
    }

    // ---- reading the list ----

    private ILocator TitleCells => Main.Locator("tbody tr td[data-label='Title'] .mud-typography-subtitle2");

    // The task titles as listed (use with Expect(...).ToHaveTextAsync(array) to wait for an order).
    public ILocator Titles => TitleCells;

    public ILocator Row(string title) =>
        Main.Locator("tbody tr").Filter(new()
        {
            Has = Page.Locator("td[data-label='Title'] .mud-typography-subtitle2").Filter(new() { HasTextRegex = Exactly(title) })
        });

    public async Task<IReadOnlyList<string>> TitlesInOrderAsync()
    {
        await WaitForListAsync();
        return await TitleCells.AllInnerTextsAsync();
    }

    public ILocator EmptyMessage => Main.GetByText("You have no tasks yet", new() { Exact = false });

    public ILocator NoMatchesMessage => Main.GetByText("No tasks match the current filters.");

    public ILocator StatusSelect(string title) => Main.GetByLabel($"Status for {title}", new() { Exact = true });

    public ILocator PrioritySelect(string title) => Main.GetByLabel($"Priority for {title}", new() { Exact = true });

    public ILocator DifficultySelect(string title) => Main.GetByLabel($"Difficulty for {title}", new() { Exact = true });

    public ILocator DescriptionOf(string title) => Row(title).Locator("td[data-label='Title'] .mud-typography-caption");

    public ILocator DueDateOf(string title) => Row(title).Locator("td[data-label='Due']");

    // The tag chips on one task's row (use with Expect to wait for a change).
    public ILocator TagChips(string title) => Row(title).Locator("td[data-label='Tags'] .mud-chip");

    public Task<IReadOnlyList<string>> TagsOnAsync(string title) =>
        Row(title).Locator("td[data-label='Tags'] .mud-chip").AllInnerTextsAsync();

    // ---- quick edits from the list (REQ008, REQ009) ----
    // Each change saves, shows a snackbar and reloads the list; waiting for the snackbar means
    // the save has finished before the test moves on.

    public Task SetStatusAsync(string title, string status) =>
        QuickEditAsync(StatusSelect(title), status, $"Status changed to {status}");

    public Task SetPriorityAsync(string title, string priority) =>
        QuickEditAsync(PrioritySelect(title), priority, priority == "None" ? "Priority cleared" : $"Priority changed to {priority}");

    public Task SetDifficultyAsync(string title, string difficulty) =>
        QuickEditAsync(DifficultySelect(title), difficulty, difficulty == "None" ? "Difficulty cleared" : $"Difficulty changed to {difficulty}");

    private async Task QuickEditAsync(ILocator select, string optionText, string confirmation)
    {
        await select.SelectOptionAsync(new SelectOptionValue { Label = optionText });
        try
        {
            // The snackbar appears once the change is saved. MudBlazor suppresses a duplicate
            // snackbar that is still on screen, so a missing one is not treated as a failure;
            // the tests assert the outcome themselves.
            await Snackbar.Filter(new() { HasText = confirmation }).First.WaitForAsync(new() { Timeout = 5000 });
        }
        catch (PlaywrightException) { } // timed out waiting
        await WaitForListAsync();
    }

    // ---- tags (REQ010, REQ011) ----

    public async Task<TagPickerDialog> OpenTagsAsync(string title)
    {
        await Main.GetByRole(AriaRole.Button, new() { Name = $"Add or change tags for {title}", Exact = true }).ClickAsync();
        await Dialog.WaitForAsync();
        var dialog = new TagPickerDialog(Page, Dialog);
        await dialog.WaitLoadedAsync();
        return dialog;
    }

    public async Task FilterByTagAsync(string tag)
    {
        await ChooseAsync(Main, "Tag", tag);
        await WaitForListAsync();
    }

    public async Task FilterByStatusAsync(string status)
    {
        await ChooseAsync(Main, "Status", status);
        await WaitForListAsync();
    }

    // ---- delete (REQ012) ----

    // Selects Delete on the row, then answers the confirmation.
    public async Task DeleteTaskAsync(string title, bool confirm = true)
    {
        await Main.GetByRole(AriaRole.Button, new() { Name = $"Delete {title}", Exact = true }).ClickAsync();
        await Dialog.WaitForAsync();
        await Button(Dialog, confirm ? "Delete" : "Cancel").ClickAsync();
        await Dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await WaitForListAsync();
    }

    public ILocator ConfirmationText => Dialog;
}

// The Create Task / Edit Task dialog.
public sealed class TaskDialog(IPage page, ILocator dialog) : PageObject(page)
{
    public ILocator TitleField => Field(dialog, "Title");
    public ILocator DescriptionField => Field(dialog, "Description");
    public ILocator DueDateField => Field(dialog, "Due date");

    // Edit mode loads the task asynchronously; wait until the title has its value.
    public Task WaitForValuesAsync() => Assertions.Expect(TitleField).Not.ToHaveValueAsync("");

    public async Task FillAsync(string? title, DateOnly? due, string? description = null)
    {
        if (title is not null) await TitleField.FillAsync(title);
        if (description is not null) await DescriptionField.FillAsync(description);
        if (due is { } d) await DueDateField.FillAsync(d.ToString("yyyy-MM-dd"));
    }

    public async Task ClearDueDateAsync() => await DueDateField.FillAsync("");

    public async Task SubmitAsync()
    {
        var save = dialog.GetByRole(AriaRole.Button, new() { Name = "Create", Exact = true })
            .Or(dialog.GetByRole(AriaRole.Button, new() { Name = "Save Changes", Exact = true }));
        await save.First.ClickAsync();
    }

    public async Task CancelAsync()
    {
        await Button(dialog, "Cancel").ClickAsync();
        await WaitClosedAsync();
    }

    public Task WaitClosedAsync() => dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });

    // Any error text shown in the dialog (field errors and the form alert).
    // An error with the given text shown anywhere in the dialog (field error or form alert).
    public ILocator Error(string text) =>
        dialog.Locator(".mud-input-error, .mud-input-helper-text, .mud-alert-message")
            .Filter(new() { HasText = text }).First;

    public ILocator Root => dialog;
}

// The tags popup for one task: tick tags on/off, or create a new tag.
public sealed class TagPickerDialog(IPage page, ILocator dialog) : PageObject(page)
{
    public Task WaitLoadedAsync() =>
        dialog.Locator(".mud-progress-linear").WaitForAsync(new() { State = WaitForSelectorState.Detached });

    public ILocator Checkbox(string tag) => dialog.GetByRole(AriaRole.Checkbox, new() { Name = tag, Exact = true });

    // Types a name and selects "Create and add" (the new tag is also attached).
    public async Task CreateTagAsync(string name)
    {
        await Field(dialog, "Tag name").FillAsync(name);
        await Button(dialog, "Create and add").ClickAsync();
        // Either the new tag's checkbox appears or an error is shown.
        await Checkbox(name).Or(Error).First.WaitForAsync();
    }

    public async Task SetTagAsync(string tag, bool attached)
    {
        var box = Checkbox(tag);
        if (await box.IsCheckedAsync() != attached)
        {
            await box.ClickAsync(new() { Force = true });
            // Wait for the condition (the saved state re-rendered), never a fixed time.
            await Assertions.Expect(box).ToBeCheckedAsync(new() { Checked = attached });
        }
    }

    public Task<string[]> TagNamesAsync() =>
        dialog.GetByRole(AriaRole.Checkbox).EvaluateAllAsync<string[]>(
            "els => els.map(e => (e.closest('label')?.innerText ?? e.getAttribute('aria-label') ?? '').trim())");

    public ILocator Error => dialog.Locator(".mud-input-error, .mud-alert-message").Filter(new() { HasTextRegex = new(".+") }).First;

    public async Task DoneAsync()
    {
        await Button(dialog, "Done").ClickAsync();
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }
}
