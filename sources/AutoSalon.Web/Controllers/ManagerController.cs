using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

[Route("manager")]
public sealed class ManagerController(AutoSalonDbContext db, IConfiguration configuration) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) => View(new ManagerLoginModel());

    [AllowAnonymous, HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(ManagerLoginModel model, string? returnUrl = null)
    {
        var configuredUser = configuration["Manager:Username"] ?? "manager";
        var configuredPassword = configuration["Manager:Password"] ?? string.Empty;
        var usernameMatches = FixedEquals(model.Username, configuredUser);
        var passwordMatches = FixedEquals(model.Password, configuredPassword);
        if (!ModelState.IsValid || configuredPassword.Length == 0 || !usernameMatches || !passwordMatches)
        {
            ModelState.AddModelError(string.Empty, "Проверьте логин и пароль.");
            return View(model);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, configuredUser),
            new Claim(ClaimTypes.Role, "Manager")
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/manager");
    }

    [Authorize(Roles = "Manager"), HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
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
        return View(new ManagerDashboardModel { Vehicles = vehicles, Requests = requests, Sales = sales });
    }

    [Authorize(Roles = "Manager"), HttpGet("vehicles/new")]
    public IActionResult NewVehicle() => View(new NewVehicleModel());

    [Authorize(Roles = "Manager"), HttpPost("vehicles/new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> NewVehicle(NewVehicleModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var vehicle = Vehicle.Create(model.Vin, model.Brand, model.VehicleModel, model.Year, model.Mileage,
                checked((long)Math.Round(model.PriceRub * 100m, MidpointRounding.AwayFromZero)), DateTime.UtcNow.Year);
            db.Vehicles.Add(vehicle);
            await db.SaveChangesAsync(cancellationToken);
            TempData["ManagerNotice"] = "Автомобиль добавлен в каталог.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception exception) when (exception is ArgumentException or DbUpdateException or OverflowException)
        {
            ModelState.AddModelError(string.Empty, "Не удалось добавить автомобиль. Проверьте поля и уникальность VIN.");
            return View(model);
        }
    }

    [Authorize(Roles = "Manager"), HttpPost("vehicles/{id:int}/price"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePrice(int id, decimal priceRub, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            vehicle.ChangePrice(checked((long)Math.Round(priceRub * 100m, MidpointRounding.AwayFromZero)));
            await db.SaveChangesAsync(cancellationToken);
            TempData["ManagerNotice"] = "Цена автомобиля обновлена.";
        }
        catch (Exception exception) when (exception is ArgumentException or DbUpdateException or OverflowException)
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
            request.Cancel(vehicle);
            await db.SaveChangesAsync(cancellationToken);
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
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return NotFound();
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return NotFound();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            request.CompleteSale(vehicle);
            db.Sales.Add(Sale.Create(vehicle.Id, request, DateTimeOffset.UtcNow, User.Identity?.Name ?? "manager"));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["ManagerNotice"] = "Продажа оформлена и добавлена в журнал.";
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException or DbUpdateConcurrencyException)
        {
            TempData["ManagerNotice"] = "Продажу не удалось оформить. Проверьте статус заявки и автомобиля.";
        }
        return RedirectToAction(nameof(Index));
    }

    private static bool FixedEquals(string provided, string configured)
    {
        var left = Encoding.UTF8.GetBytes(provided ?? string.Empty);
        var right = Encoding.UTF8.GetBytes(configured ?? string.Empty);
        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }
}
