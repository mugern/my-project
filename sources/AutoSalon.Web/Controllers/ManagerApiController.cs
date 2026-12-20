using AutoSalon.Web.Models;
using System.ComponentModel.DataAnnotations;
using Application.Sales;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/manager")]
public sealed class ManagerApiController(AutoSalonDbContext db, IPurchaseSaleCompletionService saleCompletion) : ControllerBase
{
    [HttpPost("requests/{id:int}/sell")]
    public async Task<ActionResult<ManagerSaleDto>> SellRequest(int id, CancellationToken cancellationToken)
    {
        var managerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(managerId)) return Unauthorized();
        var result = await saleCompletion.CompleteAsync(id, managerId, cancellationToken);
        return result.Status switch
        {
            PurchaseSaleCompletionStatus.Completed => CreatedAtAction(nameof(GetSale), new { id = result.SaleId },
                new ManagerSaleDto(result.SaleId!.Value, result.AmountKopecks!.Value, result.ClosedRequestCount)),
            PurchaseSaleCompletionStatus.RequestNotFound => NotFound(),
            _ => Conflict(new { message = "Продажу не удалось оформить: заявка изменена или машина уже продана." })
        };
    }

    [HttpGet("sales/{id:int}")]
    public async Task<ActionResult<ManagerSaleDto>> GetSale(int id, CancellationToken cancellationToken)
    {
        var sale = await db.Sales.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return sale is null
            ? NotFound()
            : Ok(new ManagerSaleDto(sale.Id, sale.AmountKopecks, 0));
    }

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyList<ManagerSaleRow>>> GetSales(CancellationToken cancellationToken)
    {
        var sales = await (from sale in db.Sales.AsNoTracking()
                           join vehicle in db.Vehicles.AsNoTracking() on sale.VehicleId equals vehicle.Id
                           join request in db.PurchaseRequests.AsNoTracking() on sale.PurchaseRequestId equals request.Id
                           select new ManagerSaleRow(sale.Id, vehicle.Brand + " " + vehicle.Model,
                               request.CustomerName, sale.AmountKopecks, sale.SoldAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(sales.OrderByDescending(sale => sale.SoldAtUtc));
    }

    [HttpPost("requests/{id:int}/confirm")]
    public async Task<IActionResult> ConfirmRequest(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return NotFound();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return NotFound();

        try
        {
            request.Confirm(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { requestId = request.Id, status = request.Status.ToString(), agreedPriceKopecks = request.AgreedPriceKopecks });
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException)
        {
            return Conflict(new { message = "Заявку уже подтвердили или состояние автомобиля изменилось. Обновите список." });
        }
    }

    [HttpPost("requests/{id:int}/cancel")]
    public async Task<IActionResult> CancelRequest(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return NotFound();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return NotFound();

        try
        {
            request.Cancel(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { requestId = request.Id, status = request.Status.ToString(), vehicleStatus = vehicle.Status.ToString() });
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException)
        {
            return Conflict(new { message = "Заявка уже изменена. Обновите список и повторите попытку." });
        }
    }

    [HttpGet("vehicles/{id:int}")]
    public async Task<ActionResult<ManagerVehicleDto>> GetVehicle(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return vehicle is null
            ? NotFound()
            : Ok(ManagerVehicleDto.From(vehicle));
    }

    [HttpGet("vehicles")]
    public async Task<ActionResult<IReadOnlyList<ManagerVehicleDto>>> GetVehicles(CancellationToken cancellationToken)
    {
        var vehicles = await db.Vehicles.AsNoTracking().OrderBy(item => item.Brand).ThenBy(item => item.Model)
            .Select(item => ManagerVehicleDto.From(item))
            .ToListAsync(cancellationToken);
        return Ok(vehicles);
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IReadOnlyList<ManagerRequestDto>>> GetRequests(CancellationToken cancellationToken)
    {
        var requests = await (from request in db.PurchaseRequests.AsNoTracking()
                              join vehicle in db.Vehicles.AsNoTracking() on request.VehicleId equals vehicle.Id
                              select new ManagerRequestDto(request.Id, request.VehicleId, vehicle.Brand, vehicle.Model,
                                  request.CustomerName, request.CustomerPhone, request.CreatedAtUtc, request.Status.ToString()))
            .ToListAsync(cancellationToken);
        return Ok(requests.OrderByDescending(request => request.CreatedAtUtc));
    }

    [HttpPost("vehicles")]
    public async Task<ActionResult<ManagerVehicleDto>> CreateVehicle([FromBody] CreateManagerVehicleInput input, CancellationToken cancellationToken)
    {
        Vehicle vehicle;
        try
        {
            vehicle = new Vehicle(input.Vin, input.Brand, input.Model, input.Year, input.Mileage,
                checked((long)Math.Round(input.PriceRub * 100m, MidpointRounding.AwayFromZero)), DateTime.UtcNow.Year, input.ToSpecifications());
            vehicle.ChangeDescription(input.Description);
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException)
        {
            return BadRequest(new { message = "Проверьте поля автомобиля." });
        }

        db.Vehicles.Add(vehicle);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Автомобиль с таким VIN уже существует." });
        }

        var response = ManagerVehicleDto.From(vehicle);
        return Created($"/api/manager/vehicles/{vehicle.Id}", response);
    }

    [HttpPut("vehicles/{id:int}")]
    public async Task<IActionResult> EditVehicle(int id, [FromBody] EditManagerVehicleInput input, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            var specifications = input.ToSpecifications();
            vehicle.ChangeDetails(input.Brand, input.Model, input.Year, input.Mileage, DateTime.UtcNow.Year);
            vehicle.ChangeSpecifications(specifications);
            if (input.Description is not null) vehicle.ChangeDescription(input.Description);
            if (input.PriceRub.HasValue)
            {
                vehicle.ChangePrice(checked((long)Math.Round(input.PriceRub.Value * 100m, MidpointRounding.AwayFromZero)));
            }
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            return Conflict(new { message = "Проверьте поля и статус автомобиля." });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Не удалось сохранить автомобиль." });
        }
        return NoContent();
    }
}

public sealed record ManagerVehicleDto(int Id, string Vin, string Brand, string Model, int Year, int Mileage, long PriceKopecks,
    string Status, PowertrainType Powertrain, DrivetrainType Drive, TransmissionType Transmission, int? EngineDisplacementCc, int? Horsepower, string? Description)
{
    public static ManagerVehicleDto From(Vehicle vehicle) => new(vehicle.Id, vehicle.Vin, vehicle.Brand, vehicle.Model,
        vehicle.Year, vehicle.Mileage, vehicle.PriceKopecks, vehicle.Status.ToString(), vehicle.Powertrain, vehicle.Drive,
        vehicle.Transmission, vehicle.EngineDisplacementCc, vehicle.Horsepower, vehicle.Description);
}
public sealed record ManagerRequestDto(int Id, int VehicleId, string Brand, string Model, string CustomerName, string CustomerPhone, DateTimeOffset CreatedAtUtc, string Status);
public sealed record ManagerSaleDto(int SaleId, long AmountKopecks, int ClosedRequestCount);

public sealed class CreateManagerVehicleInput : VehicleEditorInput
{
    [Required, StringLength(17, MinimumLength = 17)] public string Vin { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Brand { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Model { get; set; } = string.Empty;
    [Range(1886, 2100)] public int Year { get; set; }
    [Range(0, 2_000_000)] public int Mileage { get; set; }
    [Range(typeof(decimal), "1", "1000000000")] public decimal PriceRub { get; set; }
}

public sealed class EditManagerVehicleInput : VehicleEditorInput
{
    [Required, StringLength(80)] public string Brand { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Model { get; set; } = string.Empty;
    [Range(1886, 2100)] public int Year { get; set; }
    [Range(0, 2_000_000)] public int Mileage { get; set; }
    [Range(typeof(decimal), "1", "1000000000")] public decimal? PriceRub { get; set; }
}
