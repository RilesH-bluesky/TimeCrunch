using TimeCrunch.Models;
using TimeCrunch.Services;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

// AnalyticsService with a real database and a fixed clock: it must read only the owner's rows
// and pass "today" from the clock to the calculator.
public class AnAnalyticsService
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private InMemoryDbContextFactory _db = null!;
    private string _owner = null!;
    private string _other = null!;

    // A clock fixed at Now, in UTC, so the test does not depend on when or where it runs.
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    [SetUp]
    public void Setup()
    {
        _db = new InMemoryDbContextFactory();
        _owner = _db.AddUser("owner");
        _other = _db.AddUser("other");
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public async Task ShouldSummariseOnlyTheOwnersData()
    {
        //Arrange
        _db.Save(new TaskItem { OwnerId = _owner, Name = "Mine open", DueDate = Today.AddDays(-1) });
        _db.Save(new TaskItem
        {
            OwnerId = _owner, Name = "Mine done", DueDate = Today, Status = TaskItemStatus.Completed,
            CreatedUtc = Now.UtcDateTime.AddDays(-2), CompletedUtc = Now.UtcDateTime
        });
        _db.Save(new TaskItem { OwnerId = _other, Name = "Theirs", DueDate = Today });
        _db.Save(new Goal { OwnerId = _owner, Name = "My goal", Status = GoalStatus.Achieved });
        _db.Save(new Goal { OwnerId = _other, Name = "Their goal" });
        _db.Save(new JournalEntry { OwnerId = _owner, Title = "Today", CreatedUtc = Now.UtcDateTime });
        AnalyticsService sut = new(_db, new FixedClock());

        //Act
        var summary = await sut.GetSummaryAsync(_owner, 7);

        //Assert
        Assert.That(summary.Today, Is.EqualTo(Today));
        Assert.That(summary.TotalTasks, Is.EqualTo(2));
        Assert.That(summary.OverdueOpenTasks, Is.EqualTo(1));
        Assert.That(summary.CompletedInPeriod, Is.EqualTo(1));
        Assert.That(summary.AverageDaysToComplete, Is.EqualTo(2.0));
        Assert.That(summary.TotalGoals, Is.EqualTo(1));
        Assert.That(summary.AchievedGoals, Is.EqualTo(1));
        Assert.That(summary.JournalEntriesInPeriod, Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldIncludeAttachedTasksInGoalProgress()
    {
        //Arrange
        var done = _db.Save(new TaskItem { OwnerId = _owner, Name = "a", DueDate = Today, Status = TaskItemStatus.Completed, CompletedUtc = Now.UtcDateTime });
        var open = _db.Save(new TaskItem { OwnerId = _owner, Name = "b", DueDate = Today });
        using (var context = _db.CreateDbContext())
        {
            var goal = new Goal { OwnerId = _owner, Name = "Half done" };
            context.Attach(done);
            context.Attach(open);
            goal.Tasks.AddRange([done, open]);
            context.Goals.Add(goal);
            context.SaveChanges();
        }
        AnalyticsService sut = new(_db, new FixedClock());

        //Act
        var summary = await sut.GetSummaryAsync(_owner, 30);

        //Assert
        Assert.That(summary.AverageGoalProgressPercent, Is.EqualTo(50.0));
    }

    [TestCase(0)]
    [TestCase(365)]
    public async Task ShouldFallBackToSevenDaysForAnUnsupportedPeriod(int period)
    {
        //Arrange
        AnalyticsService sut = new(_db, new FixedClock());

        //Act
        var summary = await sut.GetSummaryAsync(_owner, period);

        //Assert
        Assert.That(summary.PeriodDays, Is.EqualTo(7));
        Assert.That(summary.HasData, Is.False);
    }
}
