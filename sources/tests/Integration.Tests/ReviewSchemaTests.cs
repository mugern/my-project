using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Integration.Tests;

public sealed class ReviewSchemaTests
{
    [Test]
    public async Task LegacySqliteUpgradeIsRepeatableAndPreservesVehicles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"reviews-schema-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<AutoSalonDbContext>()
                .UseSqlite($"Data Source={path};Foreign Keys=True").Options;
            await using var db = new AutoSalonDbContext(options);
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE \"Vehicles\" (\"Id\" INTEGER PRIMARY KEY, \"Brand\" TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO \"Vehicles\" (\"Id\", \"Brand\") VALUES (1, 'Test')");
            await SqliteReviewSchema.EnsureCreatedAsync(db);
            await SqliteReviewSchema.EnsureCreatedAsync(db);
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM \"Vehicles\" WHERE \"Brand\" = 'Test' AND \"Description\" IS NULL";
            Assert.That(Convert.ToInt32(await command.ExecuteScalarAsync()), Is.EqualTo(1));
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Reviews','ReviewPhotos')";
            Assert.That(Convert.ToInt32(await command.ExecuteScalarAsync()), Is.EqualTo(2));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
