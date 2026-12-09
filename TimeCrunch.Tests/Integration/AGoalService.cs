using TimeCrunch.Models;
using TimeCrunch.Services;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

public class AGoalService
{
    private static readonly DateOnly Today = new(2026, 11, 4);

    private InMemoryDbContextFactory _db = null!;
    private string _owner = null!;
    private string _other = null!;

    [SetUp]
    public void Setup()
    {
        _db = new InMemoryDbContextFactory();
        _owner = _db.AddUser("owner");
        _other = _db.AddUser("other");
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    // ---- behaviour that needs the database ----

    [Test]
    public async Task ShouldTrackNumericProgressTowardsTheTarget()
    {
        //Arrange
        GoalService sut = new(_db);
        await sut.CreateAsync(_owner, "Read books", null, GoalType.Quantitative, 12, 0, null);
        var goalId = (await sut.GetGoalsAsync(_owner)).Single().Id;

        //Act
        var result = await sut.UpdateProgressAsync(_owner, goalId, 3);

        //Assert
        var goal = (await sut.GetGoalAsync(_owner, goalId))!;
        Assert.That(result.Succeeded, Is.True);
        Assert.That(goal.NumericPercent(), Is.EqualTo(25.0));
    }

    [Test]
    public async Task ShouldRefuseNumericProgressOnAQualitativeGoal()
    {
        //Arrange
        GoalService sut = new(_db);
        var goal = _db.Save(new Goal { Name = "Be healthier", Type = GoalType.Qualitative, OwnerId = _owner });

        //Act
        var result = await sut.UpdateProgressAsync(_owner, goal.Id, 5);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Only quantitative goals track a numeric value."));
    }

    [Test]
    public async Task ShouldReportTaskProgressWhenAttachedTasksAreCompleted()
    {
        //Arrange
        GoalService sut = new(_db);
        TaskService tasks = new(_db);
        var goal = _db.Save(new Goal { Name = "Launch", OwnerId = _owner });
        var a = _db.Save(new TaskItem { Name = "a", DueDate = Today, OwnerId = _owner });
        var b = _db.Save(new TaskItem { Name = "b", DueDate = Today, OwnerId = _owner });
        await sut.AttachTasksAsync(_owner, goal.Id, new[] { a.Id, b.Id });

        //Act
        await tasks.SetStatusAsync(_owner, a.Id, TaskItemStatus.Completed);

        //Assert
        var saved = (await sut.GetGoalAsync(_owner, goal.Id))!;
        Assert.That(saved.TaskCompletion(), Is.EqualTo((1, 2)));
        Assert.That(saved.TaskCompletionPercent(), Is.EqualTo(50.0));
    }

    [Test]
    public async Task ShouldDetachATaskFromAGoalButKeepTheTask()
    {
        //Arrange
        GoalService sut = new(_db);
        TaskService tasks = new(_db);
        var goal = _db.Save(new Goal { Name = "Launch", OwnerId = _owner });
        var task = _db.Save(new TaskItem { Name = "a", DueDate = Today, OwnerId = _owner });
        await sut.AttachTasksAsync(_owner, goal.Id, new[] { task.Id });

        //Act
        var result = await sut.DetachTaskAsync(_owner, goal.Id, task.Id);

        //Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That((await sut.GetGoalAsync(_owner, goal.Id))!.Tasks, Is.Empty);
        Assert.That(await tasks.GetTaskAsync(_owner, task.Id), Is.Not.Null);
    }

    [Test]
    public async Task ShouldOnlyOfferTasksNotYetAttached()
    {
        //Arrange
        GoalService sut = new(_db);
        var goal = _db.Save(new Goal { Name = "Launch", OwnerId = _owner });
        var attached = _db.Save(new TaskItem { Name = "attached", DueDate = Today, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "free", DueDate = Today, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });
        await sut.AttachTasksAsync(_owner, goal.Id, new[] { attached.Id });

        //Act
        var available = await sut.GetAttachableTasksAsync(_owner, goal.Id);

        //Assert
        Assert.That(available.Select(t => t.Name), Is.EqualTo(new[] { "free" }));
    }

    [Test]
    public async Task ShouldIgnoreAnotherUsersTasksWhenAttaching()
    {
        //Arrange
        GoalService sut = new(_db);
        var goal = _db.Save(new Goal { Name = "Launch", OwnerId = _owner });
        var mine = _db.Save(new TaskItem { Name = "mine", DueDate = Today, OwnerId = _owner });
        var theirs = _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });

        //Act
        await sut.AttachTasksAsync(_owner, goal.Id, new[] { mine.Id, theirs.Id });

        //Assert
        var saved = (await sut.GetGoalAsync(_owner, goal.Id))!;
        Assert.That(saved.Tasks.Select(t => t.Name), Is.EqualTo(new[] { "mine" }));
    }

    [Test]
    public async Task ShouldNotChangeAnotherUsersGoal()
    {
        //Arrange
        GoalService sut = new(_db);
        var theirGoal = _db.Save(new Goal { Name = "Theirs", Type = GoalType.Quantitative, TargetValue = 10, CurrentValue = 1, OwnerId = _other });

        //Act
        var result = await sut.UpdateProgressAsync(_owner, theirGoal.Id, 9);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Goal no longer exists and cannot be updated."));
        Assert.That(_db.CreateDbContext().Goals.Single().CurrentValue, Is.EqualTo(1));
    }
}
