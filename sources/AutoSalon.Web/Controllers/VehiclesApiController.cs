using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

[ApiController]
[Route("api/vehicles")]
public sealed class VehiclesApiController(AutoSalonDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VehicleDto>>> GetVehicles(
        [FromQuery] string? brand,
        [FromQuery] long? priceFrom,
        [FromQuery] long? priceTo,
        [FromQuery] string? sort,
        CancellationToken cancellationToken)
    {
        var query = db.Vehicles.AsNoTracking().Where(vehicle => vehicle.Status == VehicleStatus.Available);
        if (!string.IsNullOrWhiteSpace(brand))
        {
            var value = brand.Trim();
            query = query.Where(vehicle => vehicle.Brand.Contains(value));
        }
        if (priceFrom is > 0) query = query.Where(vehicle => vehicle.PriceKopecks >= priceFrom * 100);
        if (priceTo is > 0) query = query.Where(vehicle => vehicle.PriceKopecks <= priceTo * 100);
        query = sort switch
        {
            "price-asc" => query.OrderBy(vehicle => vehicle.PriceKopecks),
            "price-desc" => query.OrderByDescending(vehicle => vehicle.PriceKopecks),
            _ => query.OrderBy(vehicle => vehicle.Brand).ThenBy(vehicle => vehicle.Model)
        };

        var vehicles = await query.Select(vehicle => VehicleDto.From(vehicle)).ToListAsync(cancellationToken);
        return Ok(vehicles);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleDto>> GetVehicle(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return vehicle is null ? NotFound() : Ok(VehicleDto.From(vehicle));
    }
}

public sealed record VehicleDto(int Id, string Vin, string Brand, string Model, int Year, int Mileage, long PriceKopecks, string Status)
{
    public static VehicleDto From(Vehicle vehicle) => new(
        vehicle.Id, vehicle.Vin, vehicle.Brand, vehicle.Model, vehicle.Year,
        vehicle.Mileage, vehicle.PriceKopecks, vehicle.Status.ToString());
}
