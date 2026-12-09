using TimeCrunch.Models;
using TimeCrunch.Services;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

public class ATaskService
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

    [Test]
    public async Task ShouldCreateATaskForItsOwner()
    {
        //Arrange
        TaskService sut = new(_db);

        //Act
        var result = await sut.CreateAsync(_owner, "Write report", "draft", TaskPriority.High, TaskDifficulty.Hard, Today.AddDays(3));

        //Assert
        var saved = _db.CreateDbContext().Tasks.Single();
        Assert.That(result.Succeeded, Is.True);
        Assert.That(saved.Name, Is.EqualTo("Write report"));
        Assert.That(saved.Priority, Is.EqualTo(TaskPriority.High));
        Assert.That(saved.Difficulty, Is.EqualTo(TaskDifficulty.Hard));
        Assert.That(saved.DueDate, Is.EqualTo(Today.AddDays(3)));
        Assert.That(saved.OwnerId, Is.EqualTo(_owner));
    }

    [Test]
    public async Task ShouldListTasksInRankedOrderWithCompletedLast()
    {
        //Arrange
        TaskService sut = new(_db);
        _db.Save(new TaskItem { Name = "plain-late", DueDate = Today.AddDays(5), OwnerId = _owner });
        _db.Save(new TaskItem { Name = "easy-soon", DueDate = Today.AddDays(1), Priority = TaskPriority.High, Difficulty = TaskDifficulty.Easy, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "hard-soon", DueDate = Today.AddDays(1), Priority = TaskPriority.High, Difficulty = TaskDifficulty.Hard, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "finished", DueDate = Today, Status = TaskItemStatus.Completed, CompletedUtc = DateTime.UtcNow, OwnerId = _owner });

        //Act
        var tasks = await sut.GetTasksAsync(_owner);

        //Assert
        Assert.That(tasks.Select(t => t.Name), Is.EqualTo(new[] { "hard-soon", "easy-soon", "plain-late", "finished" }));
    }

    [Test]
    public async Task ShouldListOnlyTheFiveBestOpenTasksOnTheOverview()
    {
        //Arrange
        TaskService sut = new(_db);
        for (var day = 1; day <= 7; day++)
        {
            _db.Save(new TaskItem { Name = $"open-{day}", DueDate = Today.AddDays(day), OwnerId = _owner });
        }
        _db.Save(new TaskItem { Name = "finished", DueDate = Today, Status = TaskItemStatus.Completed, CompletedUtc = DateTime.UtcNow, OwnerId = _owner });

        //Act
        var top = await sut.GetTopTasksAsync(_owner, 5);

        //Assert
        Assert.That(top.Select(t => t.Name), Is.EqualTo(new[] { "open-1", "open-2", "open-3", "open-4", "open-5" }));
    }

    [Test]
    public async Task ShouldRecordWhenATaskIsCompletedAndMoveItToTheEnd()
    {
        //Arrange
        TaskService sut = new(_db);
        var first = _db.Save(new TaskItem { Name = "first", DueDate = Today, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "second", DueDate = Today.AddDays(1), OwnerId = _owner });

        //Act
        var result = await sut.SetStatusAsync(_owner, first.Id, TaskItemStatus.Completed);

        //Assert
        var tasks = await sut.GetTasksAsync(_owner);
        Assert.That(result.Succeeded, Is.True);
        Assert.That(tasks.Select(t => t.Name), Is.EqualTo(new[] { "second", "first" }));
        Assert.That(tasks.Last().CompletedUtc, Is.Not.Null);
    }

    [Test]
    public async Task ShouldChangeAndClearAPriorityAndDifficulty()
    {
        //Arrange
        TaskService sut = new(_db);
        var task = _db.Save(new TaskItem { Name = "task", DueDate = Today, Priority = TaskPriority.Low, OwnerId = _owner });

        //Act
        await sut.SetPriorityAsync(_owner, task.Id, TaskPriority.High);
        await sut.SetDifficultyAsync(_owner, task.Id, TaskDifficulty.Hard);
        var changed = (await sut.GetTaskAsync(_owner, task.Id))!;
        await sut.SetPriorityAsync(_owner, task.Id, null);
        var cleared = (await sut.GetTaskAsync(_owner, task.Id))!;

        //Assert
        Assert.That(changed.Priority, Is.EqualTo(TaskPriority.High));
        Assert.That(changed.Difficulty, Is.EqualTo(TaskDifficulty.Hard));
        Assert.That(cleared.Priority, Is.Null);
    }

    [Test]
    public async Task ShouldOnlyDeleteTasksBelongingToItsOwner()
    {
        //Arrange
        TaskService sut = new(_db);
        var mine = _db.Save(new TaskItem { Name = "mine", DueDate = Today, OwnerId = _owner });
        var theirs = _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });

        //Act
        var deleted = await sut.DeleteAsync(_owner, mine.Id);
        var refused = await sut.DeleteAsync(_owner, theirs.Id);

        //Assert
        Assert.That(deleted.Succeeded, Is.True);
        Assert.That(refused.Succeeded, Is.False);
        Assert.That(_db.CreateDbContext().Tasks.Select(t => t.Name).ToList(), Is.EqualTo(new[] { "theirs" }));
    }

    [Test]
    public async Task ShouldNotListAnotherUsersTasks()
    {
        //Arrange
        TaskService sut = new(_db);
        _db.Save(new TaskItem { Name = "mine", DueDate = Today, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });

        //Act
        var tasks = await sut.GetTasksAsync(_owner);

        //Assert
        Assert.That(tasks.Select(t => t.Name), Is.EqualTo(new[] { "mine" }));
    }
}
