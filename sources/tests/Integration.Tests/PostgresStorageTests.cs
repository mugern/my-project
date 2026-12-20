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

    [Test]
    public async Task ConcurrentConfirmations_HaveOneWinner_AndCancellationPreservesReservation()
    {
        int vehicleId;
        int firstRequestId;
        int secondRequestId;
        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = CreateVehicle("WVWZZZ1JZXW000099");
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync();
            vehicleId = vehicle.Id;
            var first = PurchaseRequest.Create(vehicle.Id, "Первый покупатель", "+7 000 000-00-11", DateTimeOffset.UtcNow);
            var second = PurchaseRequest.Create(vehicle.Id, "Второй покупатель", "+7 000 000-00-12", DateTimeOffset.UtcNow);
            db.PurchaseRequests.AddRange(first, second);
            await db.SaveChangesAsync();
            firstRequestId = first.Id;
            secondRequestId = second.Id;
        }

        var bothLoaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseTransactions = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loadedCount = 0;

        async Task<bool> TryConfirm(int requestId)
        {
            await using var db = new AutoSalonDbContext(this.options!);
            await using var transaction = await db.Database.BeginTransactionAsync();
            var request = await db.PurchaseRequests.SingleAsync(item => item.Id == requestId);
            var vehicle = await db.Vehicles.SingleAsync(item => item.Id == request.VehicleId);
            request.Confirm(vehicle);
            if (Interlocked.Increment(ref loadedCount) == 2) bothLoaded.TrySetResult(true);
            await releaseTransactions.Task;

            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException)
            {
                return false;
            }
        }

        var firstConfirmation = TryConfirm(firstRequestId);
        var secondConfirmation = TryConfirm(secondRequestId);
        try
        {
            await bothLoaded.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally
        {
            releaseTransactions.TrySetResult(true);
        }
        var results = await Task.WhenAll(firstConfirmation, secondConfirmation);
        Assert.That(results.Count(result => result), Is.EqualTo(1));

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = await db.Vehicles.SingleAsync(item => item.Id == vehicleId);
            var requests = await db.PurchaseRequests.Where(item => item.VehicleId == vehicleId).ToListAsync();
            Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Reserved));
            Assert.That(requests.Count(item => item.Status == RequestStatus.Confirmed), Is.EqualTo(1));

            var waiting = requests.Single(item => item.Status == RequestStatus.New);
            waiting.Cancel(vehicle);
            await db.SaveChangesAsync();
            Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Reserved));

            var confirmed = requests.Single(item => item.Status == RequestStatus.Confirmed);
            confirmed.Cancel(vehicle);
            await db.SaveChangesAsync();
            Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Available));
        }
    }

    private static Vehicle CreateVehicle(string vin) =>
        new Vehicle(vin, "Тест", "Автомобиль", 2024, 12_000, 180_000_000, 2026);
}
