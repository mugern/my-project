using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Integration.Tests;

public sealed class SqliteConnectionTests
{
    [Test]
    public async Task InMemoryConnection_CreatesAndReadsRecord()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<TestDb>()
            .UseSqlite(connection)
            .Options;

        await using (var db = new TestDb(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.Notes.Add(new TestNote { Text = "SQLite is available in CI." });
            await db.SaveChangesAsync();
        }

        await using var verification = new TestDb(options);
        var note = await verification.Notes.SingleAsync();

        Assert.That(note.Text, Is.EqualTo("SQLite is available in CI."));
    }

    private sealed class TestDb(DbContextOptions<TestDb> options) : DbContext(options)
    {
        public DbSet<TestNote> Notes => this.Set<TestNote>();
    }

    private sealed class TestNote
    {
        public int Id { get; set; }

        public string Text { get; set; } = string.Empty;
    }
}
