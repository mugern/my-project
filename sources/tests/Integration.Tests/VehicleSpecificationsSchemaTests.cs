using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Integration.Tests;

public sealed class VehicleSpecificationsSchemaTests
{
    [Test]
    public async Task ExistingSqliteInventory_IsUpgradedWithoutLosingData_AndUpgradeIsRepeatable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Vehicles (Id INTEGER PRIMARY KEY, Vin TEXT NOT NULL); INSERT INTO Vehicles VALUES (1, 'existing');";
        await command.ExecuteNonQueryAsync();
        var options = new DbContextOptionsBuilder<AutoSalonDbContext>().UseSqlite(connection).Options;
        await using var db = new AutoSalonDbContext(options);

        await SqliteVehicleSpecificationsSchema.EnsureCreatedAsync(db);
        await SqliteVehicleSpecificationsSchema.EnsureCreatedAsync(db);
        command.CommandText = "SELECT Vin, Powertrain, Drive, Transmission, EngineDisplacementCc, Horsepower FROM Vehicles WHERE Id = 1";
        await using (var reader = await command.ExecuteReaderAsync())
        {
            Assert.That(await reader.ReadAsync(), Is.True);
            Assert.That(reader.GetString(0), Is.EqualTo("existing"));
            Assert.That(reader.GetInt32(1), Is.Zero);
            Assert.That(reader.GetInt32(2), Is.Zero);
            Assert.That(reader.GetInt32(3), Is.Zero);
            Assert.That(reader.IsDBNull(4), Is.True);
            Assert.That(reader.IsDBNull(5), Is.True);
        }
        command.CommandText = "UPDATE Vehicles SET EngineDisplacementCc = 1 WHERE Id = 1";
        Assert.ThrowsAsync<SqliteException>(async () => await command.ExecuteNonQueryAsync());
        command.CommandText = "UPDATE Vehicles SET Horsepower = 0 WHERE Id = 1";
        Assert.ThrowsAsync<SqliteException>(async () => await command.ExecuteNonQueryAsync());
    }
}
