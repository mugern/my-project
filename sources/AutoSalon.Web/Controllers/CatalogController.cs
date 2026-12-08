using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

public sealed class CatalogController(AutoSalonDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CatalogFilter filter, CancellationToken cancellationToken)
    {
        var query = db.Vehicles.AsNoTracking().Where(vehicle => vehicle.Status == VehicleStatus.Available);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(vehicle => vehicle.Brand.Contains(search) || vehicle.Model.Contains(search));
        }
        if (filter.PriceFrom is > 0) query = query.Where(vehicle => vehicle.PriceKopecks >= filter.PriceFrom * 100);
        if (filter.PriceTo is > 0) query = query.Where(vehicle => vehicle.PriceKopecks <= filter.PriceTo * 100);
        if (filter.YearFrom is > 1885) query = query.Where(vehicle => vehicle.Year >= filter.YearFrom);
        query = filter.Sort switch
        {
            "price-up" => query.OrderBy(vehicle => vehicle.PriceKopecks),
            "price-down" => query.OrderByDescending(vehicle => vehicle.PriceKopecks),
            _ => query.OrderByDescending(vehicle => vehicle.Year).ThenBy(vehicle => vehicle.PriceKopecks)
        };

        var vehicles = await query.ToListAsync(cancellationToken);
        var total = await db.Vehicles.AsNoTracking().CountAsync(vehicle => vehicle.Status == VehicleStatus.Available, cancellationToken);
        return View(new CatalogPageModel(filter, vehicles, total));
    }

    [HttpGet("cars/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return vehicle is null ? NotFound() : View(vehicle);
    }

    [HttpGet("cars/{id:int}/request")]
    public async Task<IActionResult> NewRequest(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        if (vehicle.Status != VehicleStatus.Available)
        {
            TempData["Notice"] = "Автомобиль уже недоступен. Выберите другое предложение.";
            return RedirectToAction(nameof(Index));
        }
        return View("Request", new RequestFormModel { VehicleId = vehicle.Id, VehicleName = $"{vehicle.Brand} {vehicle.Model}" });
    }

    [HttpPost("cars/{id:int}/request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewRequest(int id, RequestFormModel model, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        model.VehicleId = vehicle.Id;
        model.VehicleName = $"{vehicle.Brand} {vehicle.Model}";
        if (vehicle.Status != VehicleStatus.Available)
        {
            ModelState.AddModelError(string.Empty, "Автомобиль уже недоступен. Выберите другое предложение.");
        }
        if (!ModelState.IsValid) return View("Request", model);

        var request = PurchaseRequest.Create(vehicle.Id, model.CustomerName, model.CustomerPhone, DateTimeOffset.UtcNow);
        db.PurchaseRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        model.RequestId = request.Id;
        return View("RequestSent", model);
    }
}
