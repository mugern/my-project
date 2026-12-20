using Domain;

namespace AutoSalon.Web.Services;

public static class VehicleCatalogQuery
{
    public static bool ValidSpecifications(PowertrainType? powertrain, DrivetrainType? drive,
        TransmissionType? transmission, int? displacementFrom, int? displacementTo,
        int? horsepowerFrom = null, int? horsepowerTo = null) =>
        (powertrain is null || Enum.IsDefined(powertrain.Value)) &&
        (drive is null || Enum.IsDefined(drive.Value)) &&
        (transmission is null || Enum.IsDefined(transmission.Value)) &&
        displacementFrom is not (< 50 or > 30000) && displacementTo is not (< 50 or > 30000) &&
        !(displacementFrom > displacementTo) &&
        horsepowerFrom is not (< 1 or > VehicleSpecifications.MaximumHorsepower) &&
        horsepowerTo is not (< 1 or > VehicleSpecifications.MaximumHorsepower) &&
        !(horsepowerFrom > horsepowerTo);

    public static IQueryable<Vehicle> FilterSpecifications(IQueryable<Vehicle> query,
        PowertrainType? powertrain, DrivetrainType? drive, TransmissionType? transmission,
        int? displacementFrom, int? displacementTo, int? horsepowerFrom = null, int? horsepowerTo = null)
    {
        if (powertrain.HasValue) query = query.Where(vehicle => vehicle.Powertrain == powertrain.Value);
        if (drive.HasValue) query = query.Where(vehicle => vehicle.Drive == drive.Value);
        if (transmission.HasValue) query = query.Where(vehicle => vehicle.Transmission == transmission.Value);
        if (displacementFrom.HasValue) query = query.Where(vehicle => vehicle.EngineDisplacementCc >= displacementFrom.Value);
        if (displacementTo.HasValue) query = query.Where(vehicle => vehicle.EngineDisplacementCc <= displacementTo.Value);
        if (horsepowerFrom.HasValue) query = query.Where(vehicle => vehicle.Horsepower >= horsepowerFrom.Value);
        if (horsepowerTo.HasValue) query = query.Where(vehicle => vehicle.Horsepower <= horsepowerTo.Value);
        return query;
    }

    public static IOrderedQueryable<Vehicle> Sort(IQueryable<Vehicle> query, string? sort)
    {
        var ordered = sort switch
        {
            "brand" => query.OrderBy(vehicle => vehicle.Brand).ThenBy(vehicle => vehicle.Model),
            "price-up" or "price-asc" => query.OrderBy(vehicle => vehicle.PriceKopecks),
            "price-down" or "price-desc" => query.OrderByDescending(vehicle => vehicle.PriceKopecks),
            "volume-up" => query.OrderBy(vehicle => vehicle.EngineDisplacementCc == null).ThenBy(vehicle => vehicle.EngineDisplacementCc),
            "volume-down" => query.OrderBy(vehicle => vehicle.EngineDisplacementCc == null).ThenByDescending(vehicle => vehicle.EngineDisplacementCc),
            "power-up" => query.OrderBy(vehicle => vehicle.Horsepower == null).ThenBy(vehicle => vehicle.Horsepower),
            "power-down" => query.OrderBy(vehicle => vehicle.Horsepower == null).ThenByDescending(vehicle => vehicle.Horsepower),
            "powertrain" => query.OrderBy(vehicle => vehicle.Powertrain == PowertrainType.None).ThenBy(vehicle => vehicle.Powertrain),
            "drive" => query.OrderBy(vehicle => vehicle.Drive == DrivetrainType.None).ThenBy(vehicle => vehicle.Drive),
            "transmission" => query.OrderBy(vehicle => vehicle.Transmission == TransmissionType.None).ThenBy(vehicle => vehicle.Transmission),
            _ => query.OrderByDescending(vehicle => vehicle.Year).ThenBy(vehicle => vehicle.PriceKopecks),
        };
        return ordered.ThenBy(vehicle => vehicle.Id);
    }
}
