using Domain;
using Application.Sales;
using Infrastructure;
using Infrastructure.Sales;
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
            var first = vehicle.RegisterPurchaseRequest("Первый покупатель", "+7 000 000-00-11", DateTimeOffset.UtcNow);
            var second = vehicle.RegisterPurchaseRequest("Второй покупатель", "+7 000 000-00-12", DateTimeOffset.UtcNow);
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

    [Test]
    public async Task SaleCompletion_IsAtomic_Idempotent_AndClosesOtherNewRequests()
    {
        int vehicleId;
        int confirmedId;
        int waitingId;
        int availableVehicleId;
        int unconfirmedId;
        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = CreateVehicle("WVWZZZ1JZXW000098");
            var confirmed = PurchaseRequest.Create(1, "Покупатель брони", "+7 000 000-00-31", DateTimeOffset.UtcNow);
            var waiting = PurchaseRequest.Create(1, "Ожидающий покупатель", "+7 000 000-00-32", DateTimeOffset.UtcNow);
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync();
            vehicleId = vehicle.Id;
            confirmed.Confirm(vehicle);
            db.PurchaseRequests.AddRange(confirmed, waiting);
            await db.SaveChangesAsync();
            confirmedId = confirmed.Id;
            waitingId = waiting.Id;

            var available = CreateVehicle("WVWZZZ1JZXW000097");
            db.Vehicles.Add(available);
            await db.SaveChangesAsync();
            availableVehicleId = available.Id;
            var unconfirmed = PurchaseRequest.Create(available.Id, "Новая заявка", "+7 000 000-00-33", DateTimeOffset.UtcNow);
            db.PurchaseRequests.Add(unconfirmed);
            await db.SaveChangesAsync();
            unconfirmedId = unconfirmed.Id;
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var sales = new PurchaseSaleCompletionService(db, new SystemClock(TimeProvider.System));
            var completed = await sales.CompleteAsync(confirmedId, "manager-1", CancellationToken.None);
            var repeated = await sales.CompleteAsync(confirmedId, "manager-1", CancellationToken.None);
            var unconfirmed = await sales.CompleteAsync(unconfirmedId, "manager-1", CancellationToken.None);

            Assert.That(completed.Status, Is.EqualTo(PurchaseSaleCompletionStatus.Completed));
            Assert.That(completed.ClosedRequestCount, Is.EqualTo(1));
            Assert.That(repeated.Status, Is.EqualTo(PurchaseSaleCompletionStatus.InvalidState));
            Assert.That(unconfirmed.Status, Is.EqualTo(PurchaseSaleCompletionStatus.InvalidState));
        }

        await using (var db = new AutoSalonDbContext(this.options!))
        {
            Assert.That(await db.Sales.CountAsync(), Is.EqualTo(1));
            var sale = await db.Sales.SingleAsync();
            var vehicle = await db.Vehicles.SingleAsync(item => item.Id == vehicleId);
            var confirmed = await db.PurchaseRequests.SingleAsync(item => item.Id == confirmedId);
            var waiting = await db.PurchaseRequests.SingleAsync(item => item.Id == waitingId);
            var available = await db.Vehicles.SingleAsync(item => item.Id == availableVehicleId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(sale.AmountKopecks, Is.EqualTo(180_000_000));
                Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Sold));
                Assert.That(confirmed.Status, Is.EqualTo(RequestStatus.Completed));
                Assert.That(waiting.Status, Is.EqualTo(RequestStatus.Cancelled));
                Assert.That(available.Status, Is.EqualTo(VehicleStatus.Available));
            }
        }
    }

    [Test]
    public async Task ConcurrentSaleCompletions_CreateExactlyOneSale()
    {
        int requestId;
        int vehicleId;
        await using (var db = new AutoSalonDbContext(this.options!))
        {
            var vehicle = CreateVehicle("WVWZZZ1JZXW000096");
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync();
            vehicleId = vehicle.Id;
            var request = PurchaseRequest.Create(vehicle.Id, "Покупатель продажи", "+7 000 000-00-41", DateTimeOffset.UtcNow);
            request.Confirm(vehicle);
            db.PurchaseRequests.Add(request);
            await db.SaveChangesAsync();
            requestId = request.Id;
            db.PurchaseRequests.Add(PurchaseRequest.Create(vehicle.Id, "Другая заявка", "+7 000 000-00-42", DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        var clock = new SaleClockGate();
        async Task<PurchaseSaleCompletionResult> CompleteInIndependentContext()
        {
            await using var db = new AutoSalonDbContext(this.options!);
            var service = new PurchaseSaleCompletionService(db, clock);
            return await service.CompleteAsync(requestId, "manager", CancellationToken.None);
        }

        var first = Task.Run(CompleteInIndependentContext);
        var second = Task.Run(CompleteInIndependentContext);
        var results = await Task.WhenAll(first, second);

        Assert.That(results.Count(result => result.Status == PurchaseSaleCompletionStatus.Completed), Is.EqualTo(1));
        Assert.That(results.Count(result => result.Status == PurchaseSaleCompletionStatus.ConcurrencyConflict), Is.EqualTo(1));
        await using (var db = new AutoSalonDbContext(this.options!))
        {
            Assert.That(await db.Sales.CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Vehicles.SingleAsync(item => item.Id == vehicleId)).Status, Is.EqualTo(VehicleStatus.Sold));
            Assert.That(await db.PurchaseRequests.CountAsync(item => item.VehicleId == vehicleId && item.Status == RequestStatus.Cancelled), Is.EqualTo(1));
        }
    }

    private sealed class SaleClockGate : Application.Abstractions.IClock
    {
        private readonly ManualResetEventSlim release = new();
        private int callers;

        public DateTimeOffset UtcNow
        {
            get
            {
                if (Interlocked.Increment(ref this.callers) == 2) this.release.Set();
                if (!this.release.Wait(TimeSpan.FromSeconds(15))) throw new TimeoutException("Both sale transactions did not reach the commit barrier.");
                return DateTimeOffset.UtcNow;
            }
        }

        public int CurrentYear => DateTime.UtcNow.Year;
    }

    private static Vehicle CreateVehicle(string vin) =>
        new Vehicle(vin, "Тест", "Автомобиль", 2024, 12_000, 180_000_000, 2026);
}
