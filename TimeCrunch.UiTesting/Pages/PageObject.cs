using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TimeCrunch.UiTesting.Pages;

// 
// Base for all page objects. Page objects offer user actions and report what is on the page;
// they never assert (the tests decide what is correct). All selectors live in this folder.
// 
public abstract class PageObject(IPage page)
{
    protected IPage Page { get; } = page;

    // 
    // Pages are prerendered, so they are visible before they respond to clicks. The app renders a
    // hidden marker once the interactive circuit is live; waiting for it removes the most common
    // cause of flaky Blazor UI tests (acting before an asynchronous operation finished).
    // 
    public Task WaitForInteractiveAsync() =>
        Page.Locator("[data-testid='app-interactive']").WaitForAsync(new() { State = WaitForSelectorState.Attached });

    protected async Task GotoAsync(string relativeUrl)
    {
        await Page.GotoAsync(relativeUrl);
        await WaitForInteractiveAsync();
    }

    // 
    // Waits for a page's own loading bar (found by its aria-label) to disappear. Matching by label
    // matters: goal cards also contain progress bars, which must not be mistaken for loading.
    // 
    protected Task WaitForLoadingGoneAsync(string ariaLabel) =>
        Main.Locator($".mud-progress-linear[aria-label='{ariaLabel}']")
            .WaitForAsync(new() { State = WaitForSelectorState.Detached });

    // The main content area (excludes the app bar and navigation drawer).
    protected ILocator Main => Page.Locator(".mud-main-content");

    // The open MudBlazor dialog (create/edit forms, confirmations).
    protected ILocator Dialog => Page.Locator(".mud-dialog").Last;

    public ILocator Snackbar => Page.Locator(".mud-snackbar");

    protected static Regex Exactly(string text) => new("^" + Regex.Escape(text) + "$");

    // 
    // A MudBlazor text/number field found by its visible label. MudBlazor may add " *" to the label
    // of a required field, so the match allows it. Falls back to the input inside the labelled
    // control if the label is not linked to the input.
    // 
    protected static ILocator Field(ILocator scope, string label)
    {
        var rx = new Regex("^" + Regex.Escape(label) + @"\s*\*?$");
        var byLabel = scope.GetByLabel(rx);
        var byControl = scope.Locator(".mud-input-control")
            .Filter(new() { Has = scope.Page.Locator("label").Filter(new() { HasTextRegex = rx }) })
            .Locator("input, textarea");
        return byLabel.Or(byControl).First;
    }

    // Opens a MudSelect (found by its label) and picks the option with the given text.
    protected async Task ChooseAsync(ILocator scope, string label, string option)
    {
        var rx = new Regex("^" + Regex.Escape(label) + @"\s*\*?$");
        var select = scope.Locator(".mud-select")
            .Filter(new() { Has = scope.Page.Locator("label").Filter(new() { HasTextRegex = rx }) })
            .First;

        // Click the input area itself (the outer element also holds the label and helper text),
        // then wait for MudBlazor's popover to open before looking for the option.
        await select.Locator(".mud-input-control, .mud-input").First.ClickAsync();
        var popover = Page.Locator(".mud-popover-open");
        await popover.First.WaitForAsync();

        var item = popover.GetByRole(AriaRole.Option, new() { Name = option, Exact = true })
            .Or(popover.GetByText(option, new() { Exact = true }));
        await item.First.ClickAsync();
        await popover.First.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    // 
    // Submits a static (non-interactive) form and waits for the server's answer to the POST, so
    // the next step reads the resulting page rather than the one before it.
    // 
    protected async Task PostFormAsync(ILocator submitButton)
    {
        await Page.RunAndWaitForResponseAsync(() => submitButton.ClickAsync(), r => r.Request.Method == "POST");
        await Page.WaitForLoadStateAsync(LoadState.Load);
    }

    protected ILocator Button(ILocator scope, string name) =>
        scope.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
}
