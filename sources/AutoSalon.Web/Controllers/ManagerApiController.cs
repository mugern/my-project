using Application.Persistence;
using Application.Requests;
using Application.Sales;
using AutoSalon.Web.Models;
using Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AutoSalon.Web.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/manager")]
public sealed class ManagerApiController(
    IVehicleRepository vehicles,
    IPurchaseRequestRepository requests,
    ISaleRepository sales,
    IUnitOfWork unitOfWork,
    IPurchaseRequestTransitionService transitions,
    IPurchaseSaleCompletionService saleCompletion) : ControllerBase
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
        var sale = await sales.GetReadOnlyAsync(id, cancellationToken);
        return sale is null ? NotFound() : Ok(new ManagerSaleDto(sale.Id, sale.AmountKopecks, 0));
    }

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyList<ManagerSaleRow>>> GetSales(CancellationToken cancellationToken)
    {
        var items = await sales.ListDetailsAsync(cancellationToken);
        return Ok(items.Select(sale => new ManagerSaleRow(sale.Id, sale.Vehicle.Brand + " " + sale.Vehicle.Model,
            sale.PurchaseRequest.CustomerName, sale.AmountKopecks, sale.SoldAtUtc)).ToArray());
    }

    [HttpPost("requests/{id:int}/confirm")]
    public async Task<IActionResult> ConfirmRequest(int id, CancellationToken cancellationToken)
    {
        var result = await transitions.ConfirmAsync(id, cancellationToken);
        if (!result.Found) return NotFound();
        return result.Succeeded
            ? Ok(new { requestId = id, status = result.Status.ToString(), agreedPriceKopecks = result.AgreedPriceKopecks })
            : Conflict(new { message = "Заявку уже подтвердили или состояние автомобиля изменилось. Обновите список." });
    }

    [HttpPost("requests/{id:int}/cancel")]
    public async Task<IActionResult> CancelRequest(int id, CancellationToken cancellationToken)
    {
        var result = await transitions.CancelAsync(id, cancellationToken);
        if (!result.Found) return NotFound();
        return result.Succeeded
            ? Ok(new { requestId = id, status = result.Status.ToString(), vehicleStatus = result.VehicleStatus.ToString() })
            : Conflict(new { message = "Заявка уже изменена. Обновите список и повторите попытку." });
    }

    [HttpGet("vehicles/{id:int}")]
    public async Task<ActionResult<ManagerVehicleDto>> GetVehicle(int id, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetReadOnlyAsync(id, cancellationToken);
        return vehicle is null ? NotFound() : Ok(ManagerVehicleDto.From(vehicle));
    }

    [HttpGet("vehicles")]
    public async Task<ActionResult<IReadOnlyList<ManagerVehicleDto>>> GetVehicles(CancellationToken cancellationToken)
    {
        var items = await vehicles.ListForManagerAsync(cancellationToken);
        return Ok(items.Select(ManagerVehicleDto.From).ToArray());
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IReadOnlyList<ManagerRequestDto>>> GetRequests(CancellationToken cancellationToken)
    {
        var items = await requests.ListDetailsAsync(cancellationToken);
        return Ok(items.Select(request => new ManagerRequestDto(request.Id, request.VehicleId, request.Vehicle.Brand,
            request.Vehicle.Model, request.CustomerName, request.CustomerPhone, request.CreatedAtUtc, request.Status.ToString())).ToArray());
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
        await vehicles.AddAsync(vehicle, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (PersistenceException) { return Conflict(new { message = "Не удалось сохранить автомобиль. Проверьте уникальность VIN." }); }
        return Created($"/api/manager/vehicles/{vehicle.Id}", ManagerVehicleDto.From(vehicle));
    }

    [HttpPut("vehicles/{id:int}")]
    public async Task<IActionResult> EditVehicle(int id, [FromBody] EditManagerVehicleInput input, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(id, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            var specifications = input.ToSpecifications();
            vehicle.ChangeDetails(input.Brand, input.Model, input.Year, input.Mileage, DateTime.UtcNow.Year);
            vehicle.ChangeSpecifications(specifications);
            if (input.Description is not null) vehicle.ChangeDescription(input.Description);
            if (input.PriceRub.HasValue)
                vehicle.ChangePrice(checked((long)Math.Round(input.PriceRub.Value * 100m, MidpointRounding.AwayFromZero)));
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException or PersistenceException)
        {
            return Conflict(new { message = "Не удалось сохранить автомобиль. Проверьте поля и статус." });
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
