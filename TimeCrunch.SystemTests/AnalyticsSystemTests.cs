using System.Diagnostics;

namespace TimeCrunch.SystemTests;

// 
// System tests for the Analytics Board (REQ019) and export (REQ020), including the PID's
// Performance attribute: "dashboard results shall display with an average latency of two seconds".
// 
[TestFixture]
[Category("System")]
public class AnalyticsSystemTests : SystemTest
{
    [SetUp]
    public async Task SignInAsync() => await SignedInNewUserAsync("stats");

    // Two open tasks (one overdue, one High priority) and one completed on time today.
    private async Task ArrangeSomeTasksAsync()
    {
        var tasks = await Tasks.OpenAsync();
        await tasks.CreateTaskAsync("Overdue task", Today.AddDays(-1));
        await tasks.CreateTaskAsync("Important task", Today.AddDays(2));
        await tasks.CreateTaskAsync("Finished task", Today);
        await tasks.SetPriorityAsync("Important task", "High");
        await tasks.SetStatusAsync("Finished task", "Completed");
    }

    [Test, Property("ID", "ST-31"), Category("REQ019")]
    public async Task BoardSummarisesTheUsersTasks()
    {
        await ArrangeSomeTasksAsync();

        await Shell.GoToAsync("Analytics"); // REQ019 trigger: from the navigation menu
        var analytics = new AnalyticsPage(Page);
        await analytics.WaitCalculatedAsync();

        await Expect(analytics.Metric("Open tasks")).ToHaveTextAsync("2");
        await Expect(analytics.Metric("Overdue open tasks")).ToHaveTextAsync("1");
        await Expect(analytics.Metric("Completed in the last 7 days")).ToHaveTextAsync("1");
        await Expect(analytics.Metric("On-time rate")).ToHaveTextAsync("100%");
        await Expect(analytics.Metric("Completion rate (all time)")).ToHaveTextAsync("33.3%");
        await Expect(analytics.CompletionBars).ToHaveCountAsync(7);
        await Expect(analytics.CompletionBar(DateTime.Today.ToString("ddd MMM d", System.Globalization.CultureInfo.InvariantCulture)))
            .ToHaveAttributeAsync("aria-label", new Regex(": 1 tasks completed$"));
    }

    [Test, Property("ID", "ST-33"), Category("REQ020")]
    public async Task ExportDownloadsACsvOfTheBoardAndConfirms()
    {
        await ArrangeSomeTasksAsync();
        var analytics = await new AnalyticsPage(Page).OpenAsync();

        var (fileName, content) = await analytics.ExportAsync();

        Assert.That(fileName, Is.EqualTo($"timecrunch-analytics-{Today:yyyy-MM-dd}.csv"));
        var lines = content.TrimStart('﻿').ReplaceLineEndings("\n").Split('\n');
        Assert.That(lines[0], Is.EqualTo("Metric,Value"));
        Assert.That(lines, Does.Contain("Open tasks,2"));
        Assert.That(lines, Does.Contain("Completed in period,1"));
        await Expect(analytics.Snackbar.Filter(new() { HasText = "Export successful" })).ToBeVisibleAsync();
        await Expect(analytics.Heading).ToHaveTextAsync("Analytics"); // the user stays on the board
    }

    [Test, Property("ID", "ST-34"), Category("REQ020"), Category("Security")]
    public async Task ExportIsNotAvailableWhenSignedOut()
    {
        await Shell.LogOutAsync();

        await Page.GotoAsync("analytics/export?days=7");

        await Expect(Page).ToHaveURLAsync(new Regex("/login", RegexOptions.IgnoreCase));
    }

    [Test, Property("ID", "ST-35"), Category("REQ019"), Category("Performance")]
    public async Task BoardDisplaysWithinTwoSecondsOnAverage()
    {
        // PID Performance attribute. Measured from the request to the first summary value on
        // screen, over 5 loads after one warm-up load. A single-user check on a dev machine,
        // not a load test.
        await ArrangeSomeTasksAsync();
        var analytics = await new AnalyticsPage(Page).OpenAsync(); // warm-up
        var timings = new List<double>();

        for (var i = 0; i < 5; i++)
        {
            var clock = Stopwatch.StartNew();
            await Page.GotoAsync("analytics");
            await analytics.Metric("Open tasks").WaitForAsync();
            timings.Add(clock.Elapsed.TotalMilliseconds);
        }

        TestContext.Out.WriteLine($"Analytics load times (ms): {string.Join(", ", timings.Select(t => t.ToString("0")))}; average {timings.Average():0}");
        Assert.That(timings.Average(), Is.LessThan(2000));
    }
}
