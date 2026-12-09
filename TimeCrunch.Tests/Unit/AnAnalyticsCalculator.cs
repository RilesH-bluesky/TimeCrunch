using TimeCrunch.Models;
using TimeCrunch.Services;

namespace TimeCrunch.Tests.Unit;

// Pure calculation tests for the Analytics Board (REQ019) and its export (REQ020).
// Today and the time zone are fixed, so boundaries can be tested exactly.
public class AnAnalyticsCalculator
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static DateTime At(DateOnly day, int hour = 12) => day.ToDateTime(new TimeOnly(hour, 0), DateTimeKind.Utc);

    private static TaskItem Open(DateOnly due, TaskPriority? priority = null) =>
        new() { Name = "open", DueDate = due, Status = TaskItemStatus.NotStarted, Priority = priority, CreatedUtc = At(Today.AddDays(-10)) };

    private static TaskItem Done(DateOnly due, DateOnly completedOn, DateOnly? createdOn = null) =>
        new()
        {
            Name = "done", DueDate = due, Status = TaskItemStatus.Completed,
            CreatedUtc = At(createdOn ?? completedOn.AddDays(-2)), CompletedUtc = At(completedOn)
        };

    private static AnalyticsSummary Calc(IEnumerable<TaskItem>? tasks = null, IEnumerable<Goal>? goals = null,
        IEnumerable<JournalEntry>? journal = null, int period = 7) =>
        AnalyticsCalculator.Calculate((tasks ?? []).ToList(), (goals ?? []).ToList(), (journal ?? []).ToList(), Today, period, Utc);

    [Test]
    public void ShouldReportNoDataForANewUser()
    {
        //Act
        var summary = Calc();

        //Assert
        Assert.That(summary.HasData, Is.False);
        Assert.That(summary.CompletionRatePercent, Is.Null);
        Assert.That(summary.OnTimeRatePercent, Is.Null);
        Assert.That(summary.AverageDaysToComplete, Is.Null);
    }

    [Test]
    public void ShouldCountAJournalEntryAsData()
    {
        //Act
        var summary = Calc(journal: [new JournalEntry { Title = "t", CreatedUtc = At(Today) }]);

        //Assert
        Assert.That(summary.HasData, Is.True);
        Assert.That(summary.JournalEntriesInPeriod, Is.EqualTo(1));
    }

    [TestCase(5)]
    [TestCase(31)]
    [TestCase(0)]
    public void ShouldRejectAPeriodThatIsNotOffered(int period)
    {
        //Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => Calc(period: period));
    }

    [Test]
    public void ShouldTreatATaskDueYesterdayAsOverdueButNotOneDueToday()
    {
        //Arrange
        TaskItem[] tasks = [Open(Today.AddDays(-1)), Open(Today), Open(Today.AddDays(1))];

        //Act
        var summary = Calc(tasks);

        //Assert
        Assert.That(summary.OpenTasks, Is.EqualTo(3));
        Assert.That(summary.OverdueOpenTasks, Is.EqualTo(1));
    }

    [Test]
    public void ShouldCountATaskCompletedOnItsDueDateAsOnTimeAndTheDayAfterAsLate()
    {
        //Arrange
        TaskItem[] tasks = [Done(Today.AddDays(-1), Today.AddDays(-1)), Done(Today.AddDays(-2), Today.AddDays(-1))];

        //Act
        var summary = Calc(tasks);

        //Assert
        Assert.That(summary.CompletedInPeriod, Is.EqualTo(2));
        Assert.That(summary.CompletedOnTimeInPeriod, Is.EqualTo(1));
        Assert.That(summary.OnTimeRatePercent, Is.EqualTo(50.0));
    }

    [Test]
    public void ShouldIncludeTheFirstDayOfThePeriodAndExcludeTheDayBefore()
    {
        //Arrange: a 7-day period is today and the 6 days before it.
        TaskItem[] tasks = [Done(Today, Today.AddDays(-6)), Done(Today, Today.AddDays(-7))];

        //Act
        var summary = Calc(tasks, period: 7);

        //Assert
        Assert.That(summary.PeriodStart, Is.EqualTo(Today.AddDays(-6)));
        Assert.That(summary.CompletedInPeriod, Is.EqualTo(1));
        Assert.That(summary.CompletedTasks, Is.EqualTo(2), "all-time count is not limited by the period");
    }

    [Test]
    public void ShouldWorkOutTheAllTimeCompletionRate()
    {
        //Arrange
        TaskItem[] tasks = [Done(Today, Today), Open(Today), Open(Today), Open(Today)];

        //Act
        var summary = Calc(tasks);

        //Assert
        Assert.That(summary.CompletionRatePercent, Is.EqualTo(25.0));
    }

    [Test]
    public void ShouldAverageTheDaysFromCreatedToCompleted()
    {
        //Arrange
        TaskItem[] tasks = [Done(Today, Today, createdOn: Today.AddDays(-1)), Done(Today, Today, createdOn: Today.AddDays(-4))];

        //Act
        var summary = Calc(tasks);

        //Assert
        Assert.That(summary.AverageDaysToComplete, Is.EqualTo(2.5));
    }

    [Test]
    public void ShouldCountOpenTasksByPriorityIncludingNone()
    {
        //Arrange
        TaskItem[] tasks = [Open(Today, TaskPriority.High), Open(Today, TaskPriority.High), Open(Today, TaskPriority.Low), Open(Today), Done(Today, Today)];

        //Act
        var byPriority = Calc(tasks).OpenTasksByPriority;

        //Assert
        Assert.That(byPriority["High"], Is.EqualTo(2));
        Assert.That(byPriority["Medium"], Is.EqualTo(0));
        Assert.That(byPriority["Low"], Is.EqualTo(1));
        Assert.That(byPriority["None"], Is.EqualTo(1));
    }

    [Test]
    public void ShouldChartSevenDailyBucketsForASevenDayPeriod()
    {
        //Arrange
        TaskItem[] tasks = [Done(Today, Today), Done(Today, Today), Done(Today, Today.AddDays(-3))];

        //Act
        var buckets = Calc(tasks, period: 7).CompletionsOverTime;

        //Assert
        Assert.That(buckets, Has.Count.EqualTo(7));
        Assert.That(buckets[0].Start, Is.EqualTo(Today.AddDays(-6)));
        Assert.That(buckets[^1].Completed, Is.EqualTo(2));
        Assert.That(buckets[3].Completed, Is.EqualTo(1));
        Assert.That(buckets.Sum(b => b.Completed), Is.EqualTo(3));
    }

    [Test]
    public void ShouldChartWeeklyBucketsForANinetyDayPeriod()
    {
        //Arrange
        TaskItem[] tasks = [Done(Today, Today), Done(Today, Today.AddDays(-89))];

        //Act
        var buckets = Calc(tasks, period: 90).CompletionsOverTime;

        //Assert: 90 days = 12 full weeks + a 6-day last bucket.
        Assert.That(buckets, Has.Count.EqualTo(13));
        Assert.That(buckets[0].Completed, Is.EqualTo(1));
        Assert.That(buckets[^1].Completed, Is.EqualTo(1));
        Assert.That(buckets[0].Label, Does.Contain(" - "));
    }

    [Test]
    public void ShouldUseTheLocalDateWhenATaskIsCompletedLateAtNight()
    {
        //Arrange: 02:00 UTC on Dec 2 is still Dec 1 in New York.
        var newYork = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Eastern Standard Time" : "America/New_York");
        var task = new TaskItem
        {
            Name = "late", DueDate = Today.AddDays(-1), Status = TaskItemStatus.Completed,
            CreatedUtc = At(Today.AddDays(-3)), CompletedUtc = At(Today, hour: 2)
        };

        //Act
        var summary = AnalyticsCalculator.Calculate([task], [], [], Today, 7, newYork);

        //Assert
        Assert.That(summary.CompletedOnTimeInPeriod, Is.EqualTo(1));
    }

    [Test]
    public void ShouldAverageGoalProgressOfUnfinishedGoalsOnly()
    {
        //Arrange
        var numeric = new Goal { Type = GoalType.Quantitative, TargetValue = 10, CurrentValue = 4 };           // 40%
        var byTasks = new Goal { Type = GoalType.Qualitative, Tasks = [Done(Today, Today), Open(Today)] };   // 50%
        var achieved = new Goal { Type = GoalType.Quantitative, TargetValue = 10, CurrentValue = 10, Status = GoalStatus.Achieved };
        var noMeasure = new Goal { Type = GoalType.Qualitative };

        //Act
        var summary = Calc(goals: [numeric, byTasks, achieved, noMeasure]);

        //Assert
        Assert.That(summary.TotalGoals, Is.EqualTo(4));
        Assert.That(summary.AchievedGoals, Is.EqualTo(1));
        Assert.That(summary.AverageGoalProgressPercent, Is.EqualTo(45.0));
    }

    [Test]
    public void ShouldExportTheSummaryAndChartAsCsv()
    {
        //Arrange
        var summary = Calc([Done(Today, Today), Open(Today.AddDays(-1), TaskPriority.High)]);

        //Act
        var lines = AnalyticsCalculator.ToCsv(summary).ReplaceLineEndings("\n").Split('\n');

        //Assert
        Assert.That(lines[0], Is.EqualTo("Metric,Value"));
        Assert.That(lines, Does.Contain("Total tasks,2"));
        Assert.That(lines, Does.Contain("Overdue open tasks,1"));
        Assert.That(lines, Does.Contain("Completion rate % (all time),50"));
        Assert.That(lines, Does.Contain("Open tasks - priority High,1"));
        Assert.That(lines, Does.Contain("Period start,Period label,Tasks completed"));
        Assert.That(lines, Does.Contain($"{Today:yyyy-MM-dd},{Today.ToString("ddd MMM d", System.Globalization.CultureInfo.InvariantCulture)},1"));
    }

    [TestCase("plain", "plain")]
    [TestCase("a,b", "\"a,b\"")]
    [TestCase("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [TestCase("two\nlines", "\"two\nlines\"")]
    public void ShouldEscapeCsvFields(string field, string expected)
    {
        //Act / Assert
        Assert.That(AnalyticsCalculator.Escape(field), Is.EqualTo(expected));
    }
}
