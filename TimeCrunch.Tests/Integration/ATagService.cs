using Microsoft.EntityFrameworkCore;
using TimeCrunch.Models;
using TimeCrunch.Services;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

public class ATagService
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
    public async Task ShouldAttachANewTagToTheTaskItWasCreatedFor()
    {
        //Arrange
        TagService sut = new(_db);
        var task = _db.Save(new TaskItem { Name = "task", DueDate = Today, OwnerId = _owner });

        //Act
        var result = await sut.CreateAsync(_owner, "work", task.Id);

        //Assert
        var saved = _db.CreateDbContext().Tasks.Include(t => t.Tags).Single();
        Assert.That(result.Succeeded, Is.True);
        Assert.That(saved.Tags.Select(t => t.Name), Is.EqualTo(new[] { "work" }));
    }

    [TestCase("urgent")]
    [TestCase("URGENT")]
    [TestCase("  urgent  ")]
    public async Task ShouldRejectADuplicateNameIgnoringCaseAndSpaces(string duplicate)
    {
        //Arrange
        TagService sut = new(_db);
        _db.Save(new Tag { Name = "urgent", OwnerId = _owner });

        //Act
        var result = await sut.CreateAsync(_owner, duplicate);

        //Assert
        Assert.That(result.Error, Is.EqualTo("Tag Name Exists"));
        Assert.That(_db.CreateDbContext().Tags.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldAllowTheSameNameForADifferentUser()
    {
        //Arrange
        TagService sut = new(_db);
        _db.Save(new Tag { Name = "urgent", OwnerId = _other });

        //Act
        var result = await sut.CreateAsync(_owner, "urgent");

        //Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(_db.CreateDbContext().Tags.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task ShouldDetachATagFromATaskButKeepTheTag()
    {
        //Arrange
        TagService sut = new(_db);
        var task = _db.Save(new TaskItem { Name = "task", DueDate = Today, OwnerId = _owner });
        var tag = _db.Save(new Tag { Name = "home", OwnerId = _owner });
        await sut.SetTaskTagAsync(_owner, task.Id, tag.Id, attached: true);

        //Act
        var result = await sut.SetTaskTagAsync(_owner, task.Id, tag.Id, attached: false);

        //Assert
        var saved = _db.CreateDbContext().Tasks.Include(t => t.Tags).Single();
        Assert.That(result.Succeeded, Is.True);
        Assert.That(saved.Tags, Is.Empty);
        Assert.That(_db.CreateDbContext().Tags.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldRefuseToTagAnotherUsersTask()
    {
        //Arrange
        TagService sut = new(_db);
        var theirTask = _db.Save(new TaskItem { Name = "theirs", DueDate = Today, OwnerId = _other });
        var myTag = _db.Save(new Tag { Name = "mine", OwnerId = _owner });

        //Act
        var result = await sut.SetTaskTagAsync(_owner, theirTask.Id, myTag.Id, attached: true);

        //Assert
        Assert.That(result.Succeeded, Is.False);
        Assert.That(_db.CreateDbContext().Tasks.Include(t => t.Tags).Single().Tags, Is.Empty);
    }

    [Test]
    public async Task ShouldLetTheTaskListBeFilteredByTag()
    {
        //Arrange
        TagService sut = new(_db);
        TaskService tasks = new(_db);
        var tagged = _db.Save(new TaskItem { Name = "tagged", DueDate = Today, OwnerId = _owner });
        _db.Save(new TaskItem { Name = "plain", DueDate = Today, OwnerId = _owner });
        await sut.CreateAsync(_owner, "work", tagged.Id);
        var tagId = (await sut.GetTagsAsync(_owner)).Single().Id;

        //Act
        var filtered = await tasks.GetTasksAsync(_owner, tagId: tagId);

        //Assert
        Assert.That(filtered.Select(t => t.Name), Is.EqualTo(new[] { "tagged" }));
    }
}
