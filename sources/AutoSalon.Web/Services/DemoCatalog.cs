using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Services;

internal static class DemoCatalog
{
    private static readonly (string Vin, string Brand, string Model, int Year, int Mileage, long Price, int Photo, VehicleSpecifications Specs)[] Cars =
    [
        // Мощность в демонстрационных карточках приведена для примера.
        ("WVWZZZ1JZXW000001", "Volkswagen", "Golf", 2024, 24000, 219000000, 1, new(PowertrainType.Petrol, DrivetrainType.Front, TransmissionType.Automatic, 1498, 150)),
        ("WBA8E9G50GNU00002", "BMW", "3 серии", 2023, 38500, 348000000, 2, new(PowertrainType.Petrol, DrivetrainType.Rear, TransmissionType.Automatic, 1998, 184)),
        ("XW8ZZZ61ZHG000003", "Toyota", "Camry", 2025, 12800, 415000000, 3, new(PowertrainType.Hybrid, DrivetrainType.Front, TransmissionType.Variator, 2487, 218)),
        ("Z94CB41AAGR000004", "Kia", "Rio", 2022, 56000, 159000000, 4, new(PowertrainType.Petrol, DrivetrainType.Front, TransmissionType.Automatic, 1591, 123)),
        ("SALWA2BN8HA000005", "Land Rover", "Range Rover Evoque", 2024, 31000, 589000000, 5, new(PowertrainType.Diesel, DrivetrainType.AllWheel, TransmissionType.Automatic, 1998, 163)),
        ("WVWZZZ1JZXW000002", "Volkswagen", "Passat", 2025, 18000, 230000000, 6, new(PowertrainType.Petrol, DrivetrainType.Front, TransmissionType.Robot, 1498, 150))
    ];

    public static IEnumerable<Vehicle> CreateVehicles() => Cars.Select(car =>
        new Vehicle(car.Vin, car.Brand, car.Model, car.Year, car.Mileage, car.Price, DateTime.UtcNow.Year, car.Specs));

    // Заполняем только исходные демонстрационные записи с известными VIN и названиями.
    public static async Task FillMissingSpecificationsAsync(AutoSalonDbContext db)
    {
        var vins = Cars.Select(car => car.Vin).ToArray();
        var vehicles = await db.Vehicles.Where(vehicle => vins.Contains(vehicle.Vin)).ToListAsync();
        var changed = false;
        foreach (var vehicle in vehicles)
        {
            var demo = Cars.Single(car => car.Vin == vehicle.Vin);
            if (vehicle.Brand == demo.Brand && vehicle.Model == demo.Model && vehicle.Year == demo.Year &&
                vehicle.Status != VehicleStatus.Sold && vehicle.Horsepower is null &&
                vehicle.Powertrain == demo.Specs.Powertrain && vehicle.Drive == demo.Specs.Drive &&
                vehicle.Transmission == demo.Specs.Transmission && vehicle.EngineDisplacementCc == demo.Specs.EngineDisplacementCc)
            {
                vehicle.ChangeSpecifications(demo.Specs);
                changed = true;
                continue;
            }
            if (vehicle.Brand != demo.Brand || vehicle.Model != demo.Model || vehicle.Status == VehicleStatus.Sold ||
                vehicle.Powertrain != PowertrainType.None || vehicle.Drive != DrivetrainType.None ||
                vehicle.Transmission != TransmissionType.None || vehicle.EngineDisplacementCc.HasValue) continue;
            vehicle.ChangeSpecifications(demo.Specs);
            changed = true;
        }
        if (changed) await db.SaveChangesAsync();
    }

    public static string PhotoFor(string vin)
    {
        var photo = Cars.FirstOrDefault(car => car.Vin == vin).Photo;
        return photo == 0 ? "/images/cars/empty.svg" : $"/images/cars/{photo}.jpg";
    }
}
