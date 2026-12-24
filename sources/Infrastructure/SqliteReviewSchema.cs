using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure;

/// <summary>Добавляет описание и отзывы в существующую SQLite-базу.</summary>
public static class SqliteReviewSchema
{
    public static async Task EnsureCreatedAsync(AutoSalonDbContext db, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var hasDescription = false;
        await using (var command = db.Database.GetDbConnection().CreateCommand())
        {
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = "PRAGMA table_info(\"Vehicles\")";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                hasDescription |= reader.GetString(1).Equals("Description", StringComparison.OrdinalIgnoreCase);
        }

        if (!hasDescription)
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"Vehicles\" ADD COLUMN \"Description\" TEXT NULL CHECK (\"Description\" IS NULL OR length(\"Description\") <= 2000)", cancellationToken);

        string[] statements =
        [
            "CREATE TABLE IF NOT EXISTS \"Reviews\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Reviews\" PRIMARY KEY AUTOINCREMENT, \"DeviceHash\" TEXT NOT NULL, \"RecoveryHash\" TEXT NULL, \"Name\" TEXT NULL, \"Rating\" INTEGER NULL, \"Text\" TEXT NULL, \"CreatedAt\" INTEGER NOT NULL, \"UpdatedAt\" INTEGER NULL, \"DeletedAt\" INTEGER NULL, \"Version\" INTEGER NOT NULL, CONSTRAINT \"CK_Reviews_Rating\" CHECK (\"Rating\" IS NULL OR \"Rating\" BETWEEN 1 AND 5), CONSTRAINT \"CK_Reviews_Text\" CHECK (\"Text\" IS NULL OR length(\"Text\") BETWEEN 1 AND 1000))",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Reviews_ActiveDevice\" ON \"Reviews\" (\"DeviceHash\") WHERE \"DeletedAt\" IS NULL",
            "DROP INDEX IF EXISTS \"IX_Reviews_DeviceHash\"",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Reviews_RecoveryHash\" ON \"Reviews\" (\"RecoveryHash\")",
            "CREATE INDEX IF NOT EXISTS \"IX_Reviews_CreatedAt\" ON \"Reviews\" (\"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS \"ReviewPhotos\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_ReviewPhotos\" PRIMARY KEY AUTOINCREMENT, \"ReviewId\" INTEGER NOT NULL, \"ContentType\" TEXT NOT NULL, \"Content\" BLOB NOT NULL, CONSTRAINT \"FK_ReviewPhotos_Reviews_ReviewId\" FOREIGN KEY (\"ReviewId\") REFERENCES \"Reviews\" (\"Id\") ON DELETE CASCADE)",
            "CREATE INDEX IF NOT EXISTS \"IX_ReviewPhotos_ReviewId\" ON \"ReviewPhotos\" (\"ReviewId\")",
        ];
        foreach (var statement in statements) await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
