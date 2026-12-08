using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Integration.Tests;

public sealed class SqliteAutoSalonStorageTests
{
    [Test]
    public async Task AutoSalonSchema_EnforcesUniqueVinAndForeignKeys()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AutoSalonDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var db = new AutoSalonDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA foreign_keys";
            Assert.That(await command.ExecuteScalarAsync(), Is.EqualTo(1));

            db.Vehicles.Add(CreateVehicle("WVWZZZ1JZXW000001"));
            await db.SaveChangesAsync();
        }

        await using (var db = new AutoSalonDbContext(options))
        {
            db.Vehicles.Add(CreateVehicle("WVWZZZ1JZXW000001"));
            Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = new AutoSalonDbContext(options))
        {
            db.PurchaseRequests.Add(PurchaseRequest.Create(999, "Проверка", "+7 000 000-00-00", DateTimeOffset.UtcNow));
            Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    private static Vehicle CreateVehicle(string vin) =>
        Vehicle.Create(vin, "Тест", "Автомобиль", 2024, 12_000, 180_000_000, 2026);
}
