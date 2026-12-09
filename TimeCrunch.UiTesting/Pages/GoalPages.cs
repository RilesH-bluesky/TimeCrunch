using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TimeCrunch.UiTesting.Pages;

// The Goals page (REQ013-REQ015): goal cards, create/edit dialog and status.
public sealed class GoalsPage(IPage page) : PageObject(page)
{
    public async Task<GoalsPage> OpenAsync()
    {
        await GotoAsync("goals");
        await WaitForListAsync();
        return this;
    }

    private Task WaitForListAsync() => WaitForLoadingGoneAsync("Loading goals");

    public async Task<GoalDialog> OpenCreateDialogAsync()
    {
        await Button(Main, "Create Goal").ClickAsync();
        await Dialog.WaitForAsync();
        return new GoalDialog(Page, Dialog);
    }

    public async Task<GoalDialog> OpenEditDialogAsync(string name)
    {
        await Main.GetByRole(AriaRole.Button, new() { Name = $"Edit {name}", Exact = true }).ClickAsync();
        await Dialog.WaitForAsync();
        var dialog = new GoalDialog(Page, Dialog);
        await Assertions.Expect(dialog.TitleField).Not.ToHaveValueAsync("");
        return dialog;
    }

    public async Task CreateQualitativeGoalAsync(string name, string? description = null)
    {
        var dialog = await OpenCreateDialogAsync();
        await dialog.FillAsync(name, description);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
        await GoalLink(name).WaitForAsync();
    }

    public async Task CreateQuantitativeGoalAsync(string name, double target, double current = 0)
    {
        var dialog = await OpenCreateDialogAsync();
        await dialog.FillAsync(name);
        await dialog.MakeQuantitativeAsync(target, current);
        await dialog.SubmitAsync();
        await dialog.WaitClosedAsync();
        await GoalLink(name).WaitForAsync();
    }

    public ILocator GoalLink(string name) =>
        Main.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    // The whole card for one goal (name, type, status, progress).
    public ILocator Card(string name) =>
        Main.Locator(".mud-paper").Filter(new()
        {
            Has = Page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true })
        });

    public async Task<IReadOnlyList<string>> GoalNamesInOrderAsync()
    {
        await WaitForListAsync();
        return await Main.Locator(".mud-grid .mud-link").AllInnerTextsAsync();
    }

    public ILocator EmptyMessage => Main.GetByText("You have no goals yet", new() { Exact = false });

    public ILocator StatusSelect(string name) => Main.GetByLabel($"Status for {name}", new() { Exact = true });

    public async Task SetStatusAsync(string name, string status)
    {
        await StatusSelect(name).SelectOptionAsync(new SelectOptionValue { Label = status });
        try
        {
            await Snackbar.Filter(new() { HasText = $"Status changed to {status}" }).First
                .WaitForAsync(new() { Timeout = 5000 });
        }
        catch (PlaywrightException) { } // duplicate snackbars are suppressed; tests assert the outcome
        await WaitForListAsync();
    }

    public async Task<GoalDetailsPage> OpenGoalAsync(string name)
    {
        await GoalLink(name).ClickAsync();
        var details = new GoalDetailsPage(Page);
        await details.WaitLoadedAsync();
        return details;
    }
}

// Create Goal / Edit Goal dialog.
public sealed class GoalDialog(IPage page, ILocator dialog) : PageObject(page)
{
    public ILocator TitleField => Field(dialog, "Title");

    public async Task FillAsync(string? name, string? description = null, DateOnly? due = null)
    {
        if (name is not null) await TitleField.FillAsync(name);
        if (description is not null) await Field(dialog, "Description").FillAsync(description);
        if (due is { } d) await Field(dialog, "Due date (optional)").FillAsync(d.ToString("yyyy-MM-dd"));
    }

    public async Task MakeQuantitativeAsync(double target, double current = 0)
    {
        await ChooseAsync(dialog, "Goal type", "Quantitative");
        var targetField = Field(dialog, "Target (what you are aiming for)");
        await targetField.WaitForAsync();
        await targetField.FillAsync(target.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Field(dialog, "Current value").FillAsync(current.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await targetField.FocusAsync(); // moves focus so the numeric fields commit their values
    }

    public async Task SubmitAsync()
    {
        var save = dialog.GetByRole(AriaRole.Button, new() { Name = "Create", Exact = true })
            .Or(dialog.GetByRole(AriaRole.Button, new() { Name = "Save Changes", Exact = true }));
        await save.First.ClickAsync();
    }

    public Task WaitClosedAsync() => dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });

    // An error with the given text shown anywhere in the dialog (field error or form alert).
    public ILocator Error(string text) =>
        dialog.Locator(".mud-input-error, .mud-input-helper-text, .mud-alert-message")
            .Filter(new() { HasText = text }).First;
}

// One goal's page (REQ015, REQ016): progress, numeric progress and attached tasks.
public sealed class GoalDetailsPage(IPage page) : PageObject(page)
{
    public async Task<GoalDetailsPage> OpenAsync(int goalId)
    {
        await GotoAsync($"goals/{goalId}");
        await WaitLoadedAsync();
        return this;
    }

    public async Task WaitLoadedAsync()
    {
        await WaitForInteractiveAsync();
        await WaitForLoadingGoneAsync("Loading goal");
    }

    // The goal's Id, read from the address bar (used by the security tests).
    public int GoalId => int.Parse(Regex.Match(Page.Url, @"goals/(\d+)").Groups[1].Value);

    public ILocator Heading => Main.GetByRole(AriaRole.Heading, new() { Level = 1 });

    public ILocator NotFoundMessage => Main.GetByText("This goal no longer exists.");

    // For example "1 of 2 tasks completed (50%)" or "No tasks attached yet".
    public ILocator TaskProgressText =>
        Main.Locator(".mud-typography-caption")
            .Filter(new() { HasTextRegex = new Regex(@"tasks completed \(\d+%\)$|^No tasks attached yet$") });

    // For example "4 of 10 (40%)" (quantitative goals only).
    public ILocator TargetProgressText =>
        Main.Locator(".mud-typography-caption").Filter(new() { HasTextRegex = new Regex(@"^[\d.]+ of [\d.]+ \(\d+%\)$") });

    public async Task UpdateProgressAsync(double value)
    {
        var field = Field(Main, "Current value");
        await field.FillAsync(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await field.PressAsync("Tab"); // commit the numeric field before saving
        await Button(Main, "Update progress").ClickAsync();
        await Snackbar.Filter(new() { HasText = "Progress updated" }).First.WaitForAsync();
    }

    public async Task AttachTasksAsync(params string[] titles)
    {
        await Button(Main, "Attach Task").ClickAsync();
        await Dialog.WaitForAsync();
        await Dialog.Locator(".mud-progress-linear").WaitForAsync(new() { State = WaitForSelectorState.Detached });

        foreach (var title in titles)
        {
            // Each option reads "<title> (due <date>, <status>)".
            var box = Dialog.GetByRole(AriaRole.Checkbox, new() { NameRegex = new Regex("^" + Regex.Escape(title) + @" \(due ") });
            await box.ClickAsync(new() { Force = true });
            await Assertions.Expect(box).ToBeCheckedAsync();
        }

        await Button(Dialog, "Attach").ClickAsync();
        await Dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await WaitLoadedAsync();
    }

    public Task<IReadOnlyList<string>> AttachedTaskTitlesAsync() =>
        Main.Locator("tbody tr td[data-label='Title'] .mud-typography-subtitle2").AllInnerTextsAsync();
}
