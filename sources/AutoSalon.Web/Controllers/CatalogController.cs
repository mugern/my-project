using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

public sealed class CatalogController(AutoSalonDbContext db) : Controller
{
    [HttpGet("cars/{id:int}/request")]
    public async Task<IActionResult> NewRequest(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        if (vehicle.Status != VehicleStatus.Available)
        {
            TempData["Notice"] = "Автомобиль уже недоступен. Выберите другое предложение.";
            return Redirect("/");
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
