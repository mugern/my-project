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
    public void Reserve_AlreadyReservedVehicle_Throws()
    {
        var vehicle = CreateVehicle();
        vehicle.Reserve();

        Assert.That(vehicle.Reserve, Throws.TypeOf<InvalidOperationException>());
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

    private static Vehicle CreateVehicle(string vin = "WVWZZZ1JZXW000001", long priceKopecks = 180_000_000)
    {
        return new Vehicle(vin, "BMW", "320i", 2021, 42_000, priceKopecks, 2026);
    }
}
