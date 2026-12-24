using Domain;
using Application.Catalog;
using Application.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace AutoSalon.Web.Controllers;

[ApiController]
[Route("api/vehicles")]
public sealed class VehiclesApiController(IVehicleRepository vehicles) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VehicleDto>>> GetVehicles(
        [FromQuery] string? brand,
        [FromQuery] long? priceFrom,
        [FromQuery] long? priceTo,
        [FromQuery] string? sort,
        [FromQuery] PowertrainType? powertrain,
        [FromQuery] DrivetrainType? drive,
        [FromQuery] TransmissionType? transmission,
        [FromQuery] int? displacementFrom,
        [FromQuery] int? displacementTo,
        [FromQuery] int? horsepowerFrom,
        [FromQuery] int? horsepowerTo,
        CancellationToken cancellationToken)
    {
        var filter = new VehicleCatalogFilter(Brand: brand, PriceFrom: priceFrom, PriceTo: priceTo,
            Powertrain: powertrain, Drive: drive, Transmission: transmission, DisplacementFrom: displacementFrom,
            DisplacementTo: displacementTo, HorsepowerFrom: horsepowerFrom, HorsepowerTo: horsepowerTo, Sort: sort ?? "brand");
        if (!VehicleCatalogRules.IsValid(filter))
            return BadRequest(new { message = "Проверьте параметры фильтра." });
        var items = await vehicles.SearchAsync(filter, cancellationToken);
        return Ok(items.Select(VehicleDto.From).ToArray());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleDto>> GetVehicle(int id, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetReadOnlyAsync(id, cancellationToken);
        return vehicle is null ? NotFound() : Ok(VehicleDto.From(vehicle));
    }
}

public sealed record VehicleDto(int Id, string Vin, string Brand, string Model, int Year, int Mileage, long PriceKopecks,
    string Status, PowertrainType Powertrain, DrivetrainType Drive, TransmissionType Transmission, int? EngineDisplacementCc, int? Horsepower, string? Description)
{
    public static VehicleDto From(Vehicle vehicle) => new(
        vehicle.Id, vehicle.Vin, vehicle.Brand, vehicle.Model, vehicle.Year,
        vehicle.Mileage, vehicle.PriceKopecks, vehicle.Status.ToString(), vehicle.Powertrain, vehicle.Drive,
        vehicle.Transmission, vehicle.EngineDisplacementCc, vehicle.Horsepower, vehicle.Description);
}
