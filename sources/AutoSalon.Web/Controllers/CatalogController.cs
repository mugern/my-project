using AutoSalon.Web.Models;
using Application.Requests;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

public sealed class CatalogController(AutoSalonDbContext db, IPurchaseRequestSubmissionService submissions) : Controller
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

    [HttpGet("cars/request/sent/{requestId:int}")]
    public async Task<IActionResult> RequestSent(int requestId, CancellationToken cancellationToken)
    {
        var confirmation = await (from request in db.PurchaseRequests.AsNoTracking()
                                  join vehicle in db.Vehicles.AsNoTracking() on request.VehicleId equals vehicle.Id
                                  where request.Id == requestId
                                  select new RequestConfirmationModel(request.Id, vehicle.Brand + " " + vehicle.Model))
            .SingleOrDefaultAsync(cancellationToken);
        return confirmation is null ? NotFound() : View("RequestSent", confirmation);
    }

    [HttpPost("cars/{id:int}/request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewRequest(int id, RequestFormModel model, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        model.VehicleId = vehicle.Id;
        model.VehicleName = $"{vehicle.Brand} {vehicle.Model}";
        if (!ModelState.IsValid) return View("Request", model);

        var result = await submissions.SubmitAsync(vehicle.Id, model.CustomerName.Trim(), RussianPhone.Normalize(model.CustomerPhone)!, cancellationToken);
        if (result.Status == PurchaseRequestSubmissionStatus.VehicleNotFound) return NotFound();
        if (result.Status is PurchaseRequestSubmissionStatus.VehicleUnavailable or PurchaseRequestSubmissionStatus.ConcurrencyConflict)
        {
            ModelState.AddModelError(string.Empty, "Автомобиль уже недоступен. Обновите каталог и выберите другое предложение.");
            return View("Request", model);
        }

        return RedirectToAction(nameof(RequestSent), new { requestId = result.RequestId });
    }
}
