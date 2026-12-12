using Domain;

namespace AutoSalon.Web.Services;

internal static class DemoCatalog
{
    private static readonly (string Vin, string Brand, string Model, int Year, int Mileage, long Price, int Photo)[] Cars =
    [
        ("WVWZZZ1JZXW000001", "Volkswagen", "Golf", 2024, 24000, 219000000, 1),
        ("WBA8E9G50GNU00002", "BMW", "3 серии", 2023, 38500, 348000000, 2),
        ("XW8ZZZ61ZHG000003", "Toyota", "Camry", 2025, 12800, 415000000, 3),
        ("Z94CB41AAGR000004", "Kia", "Rio", 2022, 56000, 159000000, 4),
        ("SALWA2BN8HA000005", "Land Rover", "Range Rover Evoque", 2024, 31000, 589000000, 5),
        ("WVWZZZ1JZXW000002", "Volkswagen", "Passat", 2025, 18000, 230000000, 6)
    ];

    public static IEnumerable<Vehicle> CreateVehicles() => Cars.Select(car =>
        new Vehicle(car.Vin, car.Brand, car.Model, car.Year, car.Mileage, car.Price, DateTime.UtcNow.Year));

    public static string PhotoFor(string vin)
    {
        var photo = Cars.FirstOrDefault(car => car.Vin == vin).Photo;
        return photo == 0 ? "/images/cars/empty.svg" : $"/images/cars/{photo}.jpg";
    }
}
