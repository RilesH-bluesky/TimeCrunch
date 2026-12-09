using Deque.AxeCore.Playwright;

namespace TimeCrunch.AcceptanceTests.Steps;

// Steps for privacy (Security attribute) and accessibility (Usability attribute, PID 10.3).
[Binding]
public class PrivacyAndUsabilitySteps(IPage page, World world)
{
    private const string Pronoun = "(?:her|his|their)";

    private static readonly Dictionary<string, string> Paths = new()
    {
        ["Overview"] = "",
        ["Tasks"] = "tasks",
        ["Goals"] = "goals",
        ["Profile"] = "profile",
        ["Journal"] = "journal",
        ["Analytics"] = "analytics",
        ["Log in"] = "login",
        ["Create Account"] = "register"
    };

    // ---- privacy ----

    [When(@"^(\w+) looks at " + Pronoun + " tasks and goals$")]
    public async Task LooksAtTasksAndGoals(string name)
    {
        await new TasksPage(page).OpenAsync();
        await new GoalsPage(page).OpenAsync();
    }

    [When(@"^(\w+) opens the address of (\w+)'s goal ""(.*)""$")]
    public async Task OpensSomeoneElsesGoal(string name, string owner, string goal) =>
        await new GoalDetailsPage(page).OpenAsync(world.GoalIds[goal]);

    [Then(@"^(\w+) sees nothing that belongs to (\w+)$")]
    public async Task SeesNothingOf(string name, string owner)
    {
        // The other person's data in these scenarios is all named after them.
        await Assertions.Expect(page.Locator(".mud-main-content").GetByText(owner)).ToHaveCountAsync(0);

        var tasks = await new TasksPage(page).OpenAsync();
        await Assertions.Expect(tasks.EmptyMessage).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByText(owner)).ToHaveCountAsync(0);

        var goals = await new GoalsPage(page).OpenAsync();
        await Assertions.Expect(goals.EmptyMessage).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByText(owner)).ToHaveCountAsync(0);
    }

    // ---- accessibility ----

    [When(@"^(\w+) opens the (.+) page$")]
    public async Task OpensPage(string name, string pageName)
    {
        await page.GotoAsync(Paths[pageName]);
        await new OverviewPage(page).WaitForInteractiveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When(@"^a visitor opens the (.+) page$")]
    public async Task VisitorOpensPage(string pageName)
    {
        await page.GotoAsync(Paths[pageName]);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [Then(@"^the page has no serious or critical accessibility problems$")]
    public async Task NoSeriousAccessibilityProblems()
    {
        var result = await page.RunAxe();
        // Each failing element is listed with its HTML and axe's explanation (for contrast this
        // includes the two colours and the ratio), so the defect can be fixed from the message.
        var serious = result.Violations
            .Where(v => v.Impact is "serious" or "critical")
            .SelectMany(v => v.Nodes.Select(n =>
                $"{v.Impact}: {v.Id} | {Shorten(n.Html)} | {n.Any.FirstOrDefault()?.Message ?? v.Help}"))
            .ToList();

        // Every finding (including minor ones) is written to the test output for the metrics report.
        foreach (var v in result.Violations)
        {
            TestContext.Out.WriteLine($"axe {v.Impact}: {v.Id} - {v.Help} ({v.Nodes.Length})");
        }

        Assert.That(serious, Is.Empty, "Serious or critical accessibility violations:\n" + string.Join("\n", serious));
    }

    private static string Shorten(string html) => html.Length <= 140 ? html : html[..140] + "...";
}
