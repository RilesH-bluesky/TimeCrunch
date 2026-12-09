using TimeCrunch.Models;
using TimeCrunch.Services;
using TimeCrunch.Tests.Helpers;

namespace TimeCrunch.Tests.Integration;

// JournalService against a real (in-memory SQLite) database: REQ017 and REQ018.
public class AJournalService
{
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
    public async Task ShouldSaveATrimmedEntryForTheOwner()
    {
        //Arrange
        JournalService sut = new(_db);

        //Act
        var result = await sut.CreateAsync(_owner, "  Good day  ", "  Finished the report.  ");

        //Assert
        Assert.That(result.Succeeded, Is.True);
        var saved = _db.CreateDbContext().JournalEntries.Single();
        Assert.That(saved.Title, Is.EqualTo("Good day"));
        Assert.That(saved.Content, Is.EqualTo("Finished the report."));
        Assert.That(saved.OwnerId, Is.EqualTo(_owner));
    }

    [Test]
    public async Task ShouldListOnlyTheOwnersEntriesNewestFirst()
    {
        //Arrange
        _db.Save(new JournalEntry { OwnerId = _owner, Title = "Oldest", CreatedUtc = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc) });
        _db.Save(new JournalEntry { OwnerId = _owner, Title = "Newest", CreatedUtc = new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc) });
        _db.Save(new JournalEntry { OwnerId = _owner, Title = "Middle", CreatedUtc = new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc) });
        _db.Save(new JournalEntry { OwnerId = _other, Title = "Not mine", CreatedUtc = new DateTime(2026, 11, 4, 9, 0, 0, DateTimeKind.Utc) });
        JournalService sut = new(_db);

        //Act
        var entries = await sut.GetEntriesAsync(_owner);

        //Assert
        Assert.That(entries.Select(e => e.Title), Is.EqualTo(new[] { "Newest", "Middle", "Oldest" }));
    }

    [Test]
    public async Task ShouldReturnTheOwnersEntry()
    {
        //Arrange
        var entry = _db.Save(new JournalEntry { OwnerId = _owner, Title = "Mine", Content = "text" });
        JournalService sut = new(_db);

        //Act
        var found = await sut.GetEntryAsync(_owner, entry.Id);

        //Assert
        Assert.That(found?.Content, Is.EqualTo("text"));
    }

    [Test]
    public async Task ShouldNotReturnAnotherUsersEntry()
    {
        //Arrange
        var entry = _db.Save(new JournalEntry { OwnerId = _other, Title = "Private" });
        JournalService sut = new(_db);

        //Act
        var found = await sut.GetEntryAsync(_owner, entry.Id);

        //Assert
        Assert.That(found, Is.Null);
    }

    [Test]
    public async Task ShouldReturnNullForAnEntryThatDoesNotExist()
    {
        //Arrange
        JournalService sut = new(_db);

        //Act
        var found = await sut.GetEntryAsync(_owner, 999);

        //Assert
        Assert.That(found, Is.Null);
    }
}
