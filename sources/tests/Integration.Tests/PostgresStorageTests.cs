using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Integration.Tests;

[NonParallelizable]
public sealed class PostgresStorageTests
{
    private DbContextOptions<AutoSalonDbContext>? options;

    [OneTimeSetUp]
    public async Task ApplyMigrations()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PostgresTest");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("PostgreSQL integration tests run in the CI job with PostgreSQL 18.");
        }

        this.options = new DbContextOptionsBuilder<AutoSalonDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var db = new AutoSalonDbContext(this.options);
        await db.Database.MigrateAsync();
    }

    [SetUp]
    public async Task ResetDatabase()
    {
        await using var db = new AutoSalonDbContext(this.options!);
        if (!await db.Users.AnyAsync(user => user.Id == "manager-1"))
        {
            db.Users.Add(new Microsoft.AspNetCore.Identity.IdentityUser { Id = "manager-1", UserName = "manager-1", NormalizedUserName = "MANAGER-1" });
            await db.SaveChangesAsync();
        }
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"Sales\", \"PurchaseRequests\", \"Vehicles\" RESTART IDENTITY CASCADE");
    }

    [Test]
    public async Task PostgreSqlMigration_EnforcesStorageConstraintsAndUniqueIndexes()
    {
        int vehicleId;
        int requestId;
        int secondVehicleId;
        int secondRequestId;
        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = CreateVehicle("WVWZZZ1JZXW000001");
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync();
            vehicleId = vehicle.Id;
            var request = vehicle.RegisterPurchaseRequest("Проверка", "+7 000 000-00-00", DateTimeOffset.UtcNow);
            request.Confirm(vehicle);
            db.PurchaseRequests.Add(request);
            await db.SaveChangesAsync();
            requestId = request.Id;
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            db.Vehicles.Add(CreateVehicle("WVWZZZ1JZXW000001"));
            Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var error = Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "PurchaseRequests" ("Version", "VehicleId", "CustomerName", "CustomerPhone", "CreatedAtUtc", "Status")
                VALUES (0, 999, 'Проверка', '+7 000 000-00-00', {DateTimeOffset.UtcNow}, 'New')
                """));
            Assert.That(error!.SqlState, Is.EqualTo(PostgresErrorCodes.ForeignKeyViolation));
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var error = Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "PurchaseRequests" ("Version", "VehicleId", "CustomerName", "CustomerPhone", "CreatedAtUtc", "Status", "AgreedPriceKopecks")
                VALUES (0, {vehicleId}, 'Вторая заявка', '+7 000 000-00-01', {DateTimeOffset.UtcNow}, 'Confirmed', 180000000)
                """));
            Assert.That(error!.SqlState, Is.EqualTo(PostgresErrorCodes.UniqueViolation));
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var error = Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Vehicles" ("Version", "Vin", "Brand", "Model", "Year", "Mileage", "PriceKopecks", "Status")
                VALUES (0, 'WVWZZZ1JZXW000002', 'Тест', 'Нулевая цена', 2024, 0, 0, 'Available')
                """));
            Assert.That(error!.SqlState, Is.EqualTo(PostgresErrorCodes.CheckViolation));
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = await db.Vehicles.SingleAsync(item => item.Id == vehicleId);
            var request = await db.PurchaseRequests.SingleAsync(item => item.Id == requestId);
            request.CompleteSale(vehicle);
            db.Sales.Add(Sale.Create(vehicle.Id, request, DateTimeOffset.UtcNow, "manager-1"));

            var secondVehicle = CreateVehicle("WVWZZZ1JZXW000002");
            db.Vehicles.Add(secondVehicle);
            await db.SaveChangesAsync();
            secondVehicleId = secondVehicle.Id;
            var secondRequest = secondVehicle.RegisterPurchaseRequest("Вторая проверка", "+7 000 000-00-02", DateTimeOffset.UtcNow);
            db.PurchaseRequests.Add(secondRequest);
            await db.SaveChangesAsync();
            secondRequestId = secondRequest.Id;
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var duplicateVehicleSale = Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Sales" ("VehicleId", "PurchaseRequestId", "AmountKopecks", "SoldAtUtc", "ManagerId")
                VALUES ({vehicleId}, {secondRequestId}, 180000000, {DateTimeOffset.UtcNow}, 'manager-1')
                """));
            Assert.That(duplicateVehicleSale!.SqlState, Is.EqualTo(PostgresErrorCodes.UniqueViolation));

            var duplicateRequestSale = Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Sales" ("VehicleId", "PurchaseRequestId", "AmountKopecks", "SoldAtUtc", "ManagerId")
                VALUES ({secondVehicleId}, {requestId}, 180000000, {DateTimeOffset.UtcNow}, 'manager-1')
                """));
            Assert.That(duplicateRequestSale!.SqlState, Is.EqualTo(PostgresErrorCodes.UniqueViolation));
        }
    }

    private static Vehicle CreateVehicle(string vin) =>
        new Vehicle(vin, "Тест", "Автомобиль", 2024, 12_000, 180_000_000, 2026);
}
