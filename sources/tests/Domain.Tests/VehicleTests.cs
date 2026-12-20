using Domain;

namespace Domain.Tests;

public sealed class VehicleTests
{
    [Test]
    public void Constructor_ValidVehicle_NormalizesVinAndStartsAvailable()
    {
        var vehicle = CreateVehicle("wvwzzz1jzxw000001");

        Assert.That(vehicle.Vin, Is.EqualTo("WVWZZZ1JZXW000001"));
        Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Available));
    }

    [TestCase("SHORT")]
    [TestCase("WVWZZZ1JZXW00000I")]
    [TestCase("WVWZZZ1JZXW00000O")]
    [TestCase("WVWZZZ1JZXW00000Q")]
    public void Constructor_InvalidVin_Throws(string vin)
    {
        Assert.That(
            () => new Vehicle(vin, "BMW", "320i", 2021, 0, 100, 2026),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("vin"));
    }

    [TestCase(1885)]
    [TestCase(2028)]
    public void Constructor_YearOutsideAllowedRange_Throws(int year)
    {
        Assert.That(
            () => new Vehicle("WVWZZZ1JZXW000001", "BMW", "320i", year, 0, 100, 2026),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("year"));
    }

    [Test]
    public void Constructor_NonPositivePrice_Throws()
    {
        Assert.That(
            () => new Vehicle("WVWZZZ1JZXW000001", "BMW", "320i", 2021, 0, 0, 2026),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("priceKopecks"));
    }

    [Test]
    public void Confirm_AnotherRequestAlreadyReserved_Throws()
    {
        var vehicle = CreateVehicle();
        var first = vehicle.RegisterPurchaseRequest("Первый", "+7 900 000 00 01", DateTimeOffset.UtcNow);
        var second = vehicle.RegisterPurchaseRequest("Второй", "+7 900 000 00 02", DateTimeOffset.UtcNow);
        first.Confirm(vehicle);

        Assert.That(() => second.Confirm(vehicle), Throws.TypeOf<InvalidOperationException>());
        Assert.That(second.Status, Is.EqualTo(RequestStatus.New));
    }

    [Test]
    public void CompleteSale_ConfirmedRequest_PreservesAgreedPriceAndMarksSold()
    {
        var vehicle = CreateVehicle(priceKopecks: 180_000_000);
        var request = vehicle.RegisterPurchaseRequest(" Покупатель ", "+7 900 000 00 00", DateTimeOffset.Parse("2026-01-02T03:04:05Z"));
        request.Confirm(vehicle);
        Assert.That(() => vehicle.ChangePrice(190_000_000), Throws.TypeOf<InvalidOperationException>());

        request.CompleteSale(vehicle);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Completed));
            Assert.That(request.AgreedPriceKopecks, Is.EqualTo(180_000_000));
            Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Sold));
        }
    }

    [Test]
    public void Cancel_NewRequest_LeavesOtherReservationUntouched()
    {
        var vehicle = CreateVehicle();
        var createdAt = DateTimeOffset.Parse("2026-01-02T03:04:05Z");
        var confirmed = vehicle.RegisterPurchaseRequest("Первый", "+7 900 000 00 01", createdAt);
        var waiting = vehicle.RegisterPurchaseRequest("Второй", "+7 900 000 00 02", createdAt);
        confirmed.Confirm(vehicle);

        waiting.Cancel(vehicle);

        Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Reserved));
        Assert.That(confirmed.Status, Is.EqualTo(RequestStatus.Confirmed));
        Assert.That(waiting.Status, Is.EqualTo(RequestStatus.Cancelled));
    }

    [Test]
    public void Cancel_ConfirmedRequest_ReleasesVehicle()
    {
        var vehicle = CreateVehicle();
        var request = vehicle.RegisterPurchaseRequest("Покупатель", "+7 900 000 00 01", DateTimeOffset.UtcNow);
        request.Confirm(vehicle);

        request.Cancel(vehicle);

        Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Available));
        Assert.That(request.Status, Is.EqualTo(RequestStatus.Cancelled));
    }

    [Test]
    public void CompleteSale_ClosesOtherRequestsAndRejectsRepeatSaleAndPriceChange()
    {
        var vehicle = CreateVehicle();
        var confirmed = vehicle.RegisterPurchaseRequest("Первый", "+7 900 000 00 01", DateTimeOffset.UtcNow);
        var waiting = vehicle.RegisterPurchaseRequest("Второй", "+7 900 000 00 02", DateTimeOffset.UtcNow);
        confirmed.Confirm(vehicle);

        confirmed.CompleteSale(vehicle);

        Assert.That(waiting.Status, Is.EqualTo(RequestStatus.Cancelled));
        Assert.That(() => confirmed.CompleteSale(vehicle), Throws.TypeOf<InvalidOperationException>());
        Assert.That(() => vehicle.ChangePrice(100), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void BrandAndModel_TrimAndValidateNames()
    {
        var vehicle = new Vehicle("WVWZZZ1JZXW000001", " BMW ", " 320i ", 2021, 0, 100, 2026);
        Assert.That(vehicle.Brand, Is.EqualTo("BMW"));
        Assert.That(vehicle.Model, Is.EqualTo("320i"));
        Assert.That(() => new VehicleBrand(new string('A', 81)), Throws.TypeOf<ArgumentException>());
        Assert.That(() => new VehicleModel(new string('A', 121)), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Confirm_OtherVehicle_ThrowsWithoutChangingEitherVehicle()
    {
        var vehicle = CreateVehicle();
        var other = CreateVehicle("WVWZZZ1JZXW000002");
        var request = vehicle.RegisterPurchaseRequest("Покупатель", "+7 900 000 00 01", DateTimeOffset.UtcNow);

        Assert.That(() => request.Confirm(other), Throws.TypeOf<InvalidOperationException>());
        Assert.That(vehicle.Status, Is.EqualTo(VehicleStatus.Available));
        Assert.That(other.Status, Is.EqualTo(VehicleStatus.Available));
        Assert.That(request.Status, Is.EqualTo(RequestStatus.New));
    }

    [Test]
    public void DefaultStatuses_AreUnspecified()
    {
        Assert.That(default(VehicleStatus), Is.EqualTo(VehicleStatus.None));
        Assert.That(default(RequestStatus), Is.EqualTo(RequestStatus.None));
    }

    private static Vehicle CreateVehicle(string vin = "WVWZZZ1JZXW000001", long priceKopecks = 180_000_000)
    {
        return new Vehicle(vin, "BMW", "320i", 2021, 42_000, priceKopecks, 2026);
    }
}
