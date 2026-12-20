using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure;

/// <summary>Обновляет существующее SQLite-хранилище без потери автомобилей.</summary>
public static class SqliteVehicleSpecificationsSchema
{
    private static readonly (string Name, string Definition)[] Columns =
    [
        ("Powertrain", "INTEGER NOT NULL DEFAULT 0 CHECK (\"Powertrain\" BETWEEN 0 AND 8)"),
        ("Drive", "INTEGER NOT NULL DEFAULT 0 CHECK (\"Drive\" BETWEEN 0 AND 4)"),
        ("Transmission", "INTEGER NOT NULL DEFAULT 0 CHECK (\"Transmission\" BETWEEN 0 AND 6)"),
        ("EngineDisplacementCc", "INTEGER NULL CHECK (\"EngineDisplacementCc\" IS NULL OR \"EngineDisplacementCc\" BETWEEN 50 AND 30000)"),
        ("Horsepower", "INTEGER NULL CHECK (\"Horsepower\" IS NULL OR \"Horsepower\" BETWEEN 1 AND 10000)"),
    ];

    /// <summary>Добавляет отсутствующие столбцы и индексы. Старые значения остаются неуказанными.</summary>
    public static async Task EnsureCreatedAsync(AutoSalonDbContext db, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = db.Database.GetDbConnection().CreateCommand())
        {
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = "PRAGMA table_info(\"Vehicles\")";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) existing.Add(reader.GetString(1));
        }

        foreach (var (name, definition) in Columns)
        {
            // Имена и определения берутся только из закрытого списка Columns.
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            if (!existing.Contains(name))
            {
                command.CommandText = $"ALTER TABLE \"Vehicles\" ADD COLUMN \"{name}\" {definition}";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            command.CommandText = $"CREATE INDEX IF NOT EXISTS \"IX_Vehicles_{name}\" ON \"Vehicles\" (\"{name}\")";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
