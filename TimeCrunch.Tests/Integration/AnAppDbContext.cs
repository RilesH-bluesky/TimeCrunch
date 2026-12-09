using Microsoft.EntityFrameworkCore;
using TimeCrunch.Models;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

public class AnAppDbContext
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
    public void ShouldRejectADuplicateTagNameForTheSameUser()
    {
        //Arrange
        _db.Save(new Tag { Name = "work", OwnerId = _owner });

        //Act
        TestDelegate act = () => _db.Save(new Tag { Name = "work", OwnerId = _owner });

        //Assert
        Assert.Throws<DbUpdateException>(act);
    }

    [Test]
    public void ShouldDeleteAUsersDataWithTheUserAndLeaveEveryoneElses()
    {
        //Arrange
        _db.Save(new TaskItem { Name = "mine", DueDate = Today, OwnerId = _owner });
        _db.Save(new Goal { Name = "my goal", OwnerId = _owner });
        _db.Save(new Tag { Name = "my tag", OwnerId = _owner });
        _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });

        //Act
        using (var context = _db.CreateDbContext())
        {
            context.Users.Remove(context.Users.Single(u => u.Id == _owner));
            context.SaveChanges();
        }

        //Assert
        using var check = _db.CreateDbContext();
        Assert.That(check.Tasks.Select(t => t.Name).ToList(), Is.EqualTo(new[] { "theirs" }));
        Assert.That(check.Goals.Count(), Is.EqualTo(0));
        Assert.That(check.Tags.Count(), Is.EqualTo(0));
    }

    [Test]
    public void ShouldKeepTheTasksWhenAGoalIsDeleted()
    {
        //Arrange
        var task = new TaskItem { Name = "task", DueDate = Today, OwnerId = _owner };
        var goal = new Goal { Name = "goal", OwnerId = _owner };
        goal.Tasks.Add(task);
        _db.Save(goal);

        //Act
        using (var context = _db.CreateDbContext())
        {
            context.Goals.Remove(context.Goals.Single());
            context.SaveChanges();
        }

        //Assert
        Assert.That(_db.CreateDbContext().Tasks.Select(t => t.Name).ToList(), Is.EqualTo(new[] { "task" }));
    }
}
