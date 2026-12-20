using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Application.Sales;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Controllers;

[Authorize(Roles = "Manager")]
[Route("manager")]
public sealed class ManagerController(
    AutoSalonDbContext db,
    SignInManager<IdentityUser> signInManager,
    IPurchaseSaleCompletionService saleCompletion,
    VehiclePhotoStorage photoStorage) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) =>
        User.IsInRole("Manager") ? RedirectToAction(nameof(Index)) : View(new ManagerLoginModel());

    [AllowAnonymous, HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(ManagerLoginModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "Проверьте логин и пароль.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Проверьте логин и пароль.");
            return View(model);
        }
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/manager");
    }

    [Authorize(Roles = "Manager"), HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [Authorize(Roles = "Manager"), HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vehicles = await db.Vehicles.AsNoTracking().OrderBy(vehicle => vehicle.Status).ThenBy(vehicle => vehicle.Brand).ToListAsync(cancellationToken);
        var requests = await (from request in db.PurchaseRequests.AsNoTracking()
                              join vehicle in db.Vehicles.AsNoTracking() on request.VehicleId equals vehicle.Id
                              select new ManagerRequestRow(request.Id, vehicle.Id, vehicle.Brand + " " + vehicle.Model,
                                  request.CustomerName, request.CustomerPhone, request.CreatedAtUtc, request.Status, request.AgreedPriceKopecks))
            .ToListAsync(cancellationToken);
        requests = requests.OrderByDescending(request => request.CreatedAtUtc).ToList();
        var sales = await (from sale in db.Sales.AsNoTracking()
                           join vehicle in db.Vehicles.AsNoTracking() on sale.VehicleId equals vehicle.Id
                           join request in db.PurchaseRequests.AsNoTracking() on sale.PurchaseRequestId equals request.Id
                           select new ManagerSaleRow(sale.Id, vehicle.Brand + " " + vehicle.Model, request.CustomerName, sale.AmountKopecks, sale.SoldAtUtc))
            .ToListAsync(cancellationToken);
        sales = sales.OrderByDescending(sale => sale.SoldAtUtc).ToList();
        return View("Index", new ManagerDashboardModel { Vehicles = vehicles, Requests = requests, Sales = sales });
    }

    [Authorize(Roles = "Manager"), HttpGet("vehicles")]
    public Task<IActionResult> Vehicles(CancellationToken cancellationToken) => this.Index(cancellationToken);

    [Authorize(Roles = "Manager"), HttpGet("vehicles/{id:int}")]
    public async Task<IActionResult> VehicleCard(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();

        var photos = photoStorage.GetGallery(vehicle);
        return View("VehicleCard", new ManagerVehicleCardModel(vehicle, photos));
    }

    [Authorize(Roles = "Manager"), HttpGet("requests")]
    public Task<IActionResult> Requests(CancellationToken cancellationToken) => this.Index(cancellationToken);

    [Authorize(Roles = "Manager"), HttpGet("requests/{id:int}")]
    public async Task<IActionResult> RequestDetails(int id, CancellationToken cancellationToken)
    {
        var result = await (from request in db.PurchaseRequests.AsNoTracking()
                            join vehicle in db.Vehicles.AsNoTracking() on request.VehicleId equals vehicle.Id
                            where request.Id == id
                            select new { Request = request, Vehicle = vehicle })
            .SingleOrDefaultAsync(cancellationToken);
        if (result is null) return NotFound();

        var requestRow = new ManagerRequestRow(result.Request.Id, result.Vehicle.Id,
            result.Vehicle.Brand + " " + result.Vehicle.Model, result.Request.CustomerName,
            result.Request.CustomerPhone, result.Request.CreatedAtUtc, result.Request.Status,
            result.Request.AgreedPriceKopecks);
        var details = new ManagerRequestDetailsModel(requestRow, result.Vehicle, photoStorage.GetGallery(result.Vehicle));
        return View("RequestDetails", details);
    }

    [Authorize(Roles = "Manager"), HttpGet("sales")]
    public async Task<IActionResult> Sales(CancellationToken cancellationToken)
    {
        var sales = await (from sale in db.Sales.AsNoTracking()
                           join vehicle in db.Vehicles.AsNoTracking() on sale.VehicleId equals vehicle.Id
                           join request in db.PurchaseRequests.AsNoTracking() on sale.PurchaseRequestId equals request.Id
                           select new ManagerSaleRow(sale.Id, vehicle.Brand + " " + vehicle.Model,
                               request.CustomerName, sale.AmountKopecks, sale.SoldAtUtc))
            .ToListAsync(cancellationToken);
        return View(sales.OrderByDescending(sale => sale.SoldAtUtc).ToArray());
    }

    [Authorize(Roles = "Manager"), HttpGet("vehicles/new")]
    public IActionResult NewVehicle() => View(new NewVehicleModel());

    [Authorize(Roles = "Manager"), HttpGet("vehicles/{id:int}/edit")]
    public async Task<IActionResult> EditVehicle(int id, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        return View(new EditVehicleModel
        {
            StoredPhotos = photoStorage.GetStoredGallery(id),
            Id = vehicle.Id, Vin = vehicle.Vin, Brand = vehicle.Brand, VehicleModel = vehicle.Model,
            Year = vehicle.Year, Mileage = vehicle.Mileage, Description = vehicle.Description,
            Powertrain = vehicle.Powertrain == PowertrainType.None ? null : vehicle.Powertrain,
            Drive = vehicle.Drive == DrivetrainType.None ? null : vehicle.Drive,
            Transmission = vehicle.Transmission == TransmissionType.None ? null : vehicle.Transmission,
            EngineDisplacementCc = vehicle.EngineDisplacementCc,
            Horsepower = vehicle.Horsepower,
        });
    }

    [Authorize(Roles = "Manager"), HttpPost("vehicles/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVehicle(int id, EditVehicleModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id) return BadRequest();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        model.Vin = vehicle.Vin;
        model.StoredPhotos = photoStorage.GetStoredGallery(id);
        ModelState.Remove(nameof(model.Vin));
        if (!ModelState.IsValid) return View(model);
        try
        {
            var specifications = model.ToSpecifications();
            vehicle.ChangeDetails(model.Brand, model.VehicleModel, model.Year, model.Mileage, DateTime.UtcNow.Year);
            vehicle.ChangeSpecifications(specifications);
            vehicle.ChangeDescription(model.Description);
            await db.SaveChangesAsync(cancellationToken);
            TempData["ManagerNotice"] = "Данные автомобиля обновлены.";
            return RedirectToAction(nameof(VehicleCard), new { id });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Не удалось изменить автомобиль. Проверьте поля и его статус.");
            return View(model);
        }
    }

    [Authorize(Roles = "Manager"), HttpPost("vehicles/{id:int}/photos"), ValidateAntiForgeryToken]
    [RequestSizeLimit(90 * 1024 * 1024)]
    public async Task<IActionResult> UpdateVehiclePhotos(int id, string[] keep, List<IFormFile> photos, CancellationToken cancellationToken)
    {
        if (!await db.Vehicles.AnyAsync(vehicle => vehicle.Id == id, cancellationToken)) return NotFound();
        try
        {
            var validated = await photoStorage.ValidateAsync(photos, cancellationToken);
            await photoStorage.UpdateGalleryAsync(id, keep, validated, cancellationToken);
            TempData["ManagerNotice"] = "Фотографии обновлены.";
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            TempData["ManagerNotice"] = exception is InvalidDataException
                ? exception.Message : "Не удалось сохранить фотографии. Повторите попытку.";
        }
        return RedirectToAction(nameof(EditVehicle), new { id });
    }

    [Authorize(Roles = "Manager"), HttpPost("vehicles/new"), ValidateAntiForgeryToken]
    [RequestSizeLimit(85_000_000)]
    public async Task<IActionResult> NewVehicle(NewVehicleModel model, CancellationToken cancellationToken)
    {
        IReadOnlyList<(IFormFile File, string Extension)> photos;
        try
        {
            photos = await photoStorage.ValidateAsync(model.Photos, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            ModelState.AddModelError(nameof(model.Photos), exception.Message);
            return View(model);
        }

        if (!ModelState.IsValid) return View(model);
        try
        {
            var vehicle = new Vehicle(model.Vin, model.Brand, model.VehicleModel, model.Year, model.Mileage,
                checked((long)Math.Round(model.PriceRub * 100m, MidpointRounding.AwayFromZero)), DateTime.UtcNow.Year, model.ToSpecifications());
            vehicle.ChangeDescription(model.Description);
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            await photoStorage.SaveAsync(vehicle.Id, photos, cancellationToken);
            TempData["ManagerNotice"] = "Автомобиль добавлен в каталог.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or DbUpdateException or OverflowException)
        {
            ModelState.AddModelError(string.Empty, "Не удалось добавить автомобиль. Проверьте поля и уникальность VIN.");
            return View(model);
        }
        catch (IOException)
        {
            TempData["ManagerNotice"] = "Автомобиль добавлен, но фотографии сохранить не удалось. Добавьте их повторно.";
            return RedirectToAction(nameof(Index));
        }
    }

    [Authorize(Roles = "Manager"), HttpPost("vehicles/{id:int}/price"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePrice(int id, [FromForm] string priceRub, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        var parsed = decimal.TryParse(priceRub?.Trim().Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var amount);
        if (!parsed || amount is < 0.01m or > 1_000_000_000m || decimal.Round(amount, 2) != amount)
        {
            TempData["ManagerNotice"] = "Введите цену от 0,01 до 1 000 000 000 ₽.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            vehicle.ChangePrice(checked((long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero)));
            await db.SaveChangesAsync(cancellationToken);
            TempData["ManagerNotice"] = "Цена автомобиля обновлена.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or DbUpdateException or OverflowException)
        {
            TempData["ManagerNotice"] = "Не удалось изменить цену. Проверьте сумму и статус автомобиля.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Manager"), HttpPost("requests/{id:int}/confirm"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id, CancellationToken cancellationToken)
    {
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return NotFound();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            request.Confirm(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["ManagerNotice"] = "Бронь подтверждена. Цена зафиксирована.";
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException or DbUpdateConcurrencyException)
        {
            TempData["ManagerNotice"] = "Автомобиль уже забронирован или заявка изменилась. Обновите список.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Manager"), HttpPost("requests/{id:int}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return NotFound();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            request.Cancel(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["ManagerNotice"] = "Заявка отменена.";
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException or DbUpdateConcurrencyException)
        {
            TempData["ManagerNotice"] = "Не удалось отменить заявку. Обновите список.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Manager"), HttpPost("requests/{id:int}/sell"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Sell(int id, CancellationToken cancellationToken)
    {
        var managerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(managerId)) return Challenge();
        var result = await saleCompletion.CompleteAsync(id, managerId, cancellationToken);
        switch (result.Status)
        {
            case PurchaseSaleCompletionStatus.RequestNotFound:
                return NotFound();
            case PurchaseSaleCompletionStatus.Completed:
                TempData["ManagerNotice"] = "Продажа оформлена и добавлена в журнал.";
                break;
            default:
                TempData["ManagerNotice"] = "Продажу не удалось оформить: заявка изменена или машина уже продана.";
                break;
        }
        return RedirectToAction(nameof(Sales));
    }
}
