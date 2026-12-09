using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TimeCrunch.Data;
using TimeCrunch.Models;

namespace TimeCrunch.Tests.Helpers;

// 
// A real IDbContextFactory over an in-memory SQLite database, used by the integration tests in place
// of the NSubstitute fake that the unit tests use. Foreign keys are switched on so deletes cascade
// the way they do in the running app.
// 
public class InMemoryDbContextFactory : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public InMemoryDbContextFactory()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        using (var pragma = _connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();
        }

        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;

        using var context = CreateDbContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateDbContext() => new(_options);

    // Saves a row (tasks, goals and tags all need an owner) and returns it with its new Id.
    public T Save<T>(T entity) where T : class
    {
        using var context = CreateDbContext();
        context.Add(entity);
        context.SaveChanges();
        return entity;
    }

    // Adds a user and returns its Id.
    public string AddUser(string name)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            Email = $"{name}@example.com",
            NormalizedEmail = $"{name}@example.com".ToUpperInvariant()
        };
        return Save(user).Id;
    }

    public void Dispose() => _connection.Dispose();
}
