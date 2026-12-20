using Domain;

namespace Domain.Tests;

public sealed class VehicleSpecificationsTests
{
    [Test]
    public void Horsepower_IsStoredAndUpdated()
    {
        var vehicle = new Vehicle("WVWZZZ1JZXW000001", "Test", "Model", 2024, 0, 100, 2026);
        vehicle.ChangeSpecifications(new VehicleSpecifications(PowertrainType.Petrol, DrivetrainType.Front,
            TransmissionType.Automatic, 1500, 150));
        Assert.That(vehicle.Horsepower, Is.EqualTo(150));
        vehicle.ChangeSpecifications(new VehicleSpecifications(PowertrainType.Electric, DrivetrainType.Rear,
            TransmissionType.SingleSpeed, null, 220));
        Assert.That(vehicle.Horsepower, Is.EqualTo(220));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(10001)]
    public void InvalidHorsepower_IsRejected(int horsepower)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleSpecifications(
            PowertrainType.Petrol, DrivetrainType.Front, TransmissionType.Automatic, 1500, horsepower));
    }

    [Test]
    public void Hybrid_RequiresDisplacementAndUpdatesVehicle()
    {
        var vehicle = new Vehicle("WVWZZZ1JZXW000001", "Toyota", "Camry", 2025, 12000, 100, 2026);
        var version = vehicle.Version;
        vehicle.ChangeSpecifications(new VehicleSpecifications(PowertrainType.Hybrid, DrivetrainType.Front, TransmissionType.Variator, 2487));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vehicle.Powertrain, Is.EqualTo(PowertrainType.Hybrid));
            Assert.That(vehicle.Drive, Is.EqualTo(DrivetrainType.Front));
            Assert.That(vehicle.Transmission, Is.EqualTo(TransmissionType.Variator));
            Assert.That(vehicle.EngineDisplacementCc, Is.EqualTo(2487));
            Assert.That(vehicle.Version, Is.GreaterThan(version));
        }
    }

    [Test]
    public void Electric_HasNoCombustionEngineDisplacement()
    {
        var specs = new VehicleSpecifications(PowertrainType.Electric, DrivetrainType.AllWheel, TransmissionType.SingleSpeed, null);
        Assert.That(specs.EngineDisplacementCc, Is.Null);
        Assert.That(() => new VehicleSpecifications(PowertrainType.Electric, DrivetrainType.AllWheel, TransmissionType.SingleSpeed, 2000),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase(PowertrainType.Petrol, null)]
    [TestCase(PowertrainType.Hybrid, null)]
    [TestCase(PowertrainType.Diesel, 49)]
    [TestCase(PowertrainType.Petrol, 30001)]
    [TestCase(PowertrainType.None, 1500)]
    [TestCase((PowertrainType)99, 1500)]
    public void InvalidPowertrainOrDisplacement_IsRejected(PowertrainType powertrain, int? displacement)
    {
        Assert.That(() => new VehicleSpecifications(powertrain, DrivetrainType.Front, TransmissionType.Automatic, displacement),
            Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void MissingDriveOrTransmission_IsRejected()
    {
        Assert.That(() => new VehicleSpecifications(PowertrainType.Petrol, DrivetrainType.None, TransmissionType.Automatic, 1500),
            Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new VehicleSpecifications(PowertrainType.Petrol, DrivetrainType.Front, (TransmissionType)99, 1500),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
