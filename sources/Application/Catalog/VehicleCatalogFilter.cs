using Domain;

namespace Application.Catalog;

/// <summary>Параметры поиска автомобилей. Цены задаются в рублях.</summary>
public sealed record VehicleCatalogFilter(
    string? Search = null, string? Brand = null, long? PriceFrom = null, long? PriceTo = null,
    int? YearFrom = null, PowertrainType? Powertrain = null, DrivetrainType? Drive = null,
    TransmissionType? Transmission = null, int? DisplacementFrom = null, int? DisplacementTo = null,
    int? HorsepowerFrom = null, int? HorsepowerTo = null, string? Sort = null);

/// <summary>Общие правила проверки параметров каталога для сайта и API.</summary>
public static class VehicleCatalogRules
{
    public static bool IsValid(VehicleCatalogFilter filter) =>
        (filter.Powertrain is null || Enum.IsDefined(filter.Powertrain.Value)) &&
        (filter.Drive is null || Enum.IsDefined(filter.Drive.Value)) &&
        (filter.Transmission is null || Enum.IsDefined(filter.Transmission.Value)) &&
        filter.DisplacementFrom is not (< 50 or > 30000) && filter.DisplacementTo is not (< 50 or > 30000) &&
        !(filter.DisplacementFrom > filter.DisplacementTo) &&
        filter.HorsepowerFrom is not (< 1 or > VehicleSpecifications.MaximumHorsepower) &&
        filter.HorsepowerTo is not (< 1 or > VehicleSpecifications.MaximumHorsepower) &&
        !(filter.HorsepowerFrom > filter.HorsepowerTo) &&
        filter.PriceFrom is not (< 0 or > 1_000_000_000) && filter.PriceTo is not (< 0 or > 1_000_000_000) &&
        !(filter.PriceFrom > filter.PriceTo);
}
