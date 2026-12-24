using Application.Management;
using AutoSalon.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoSalon.Web.Controllers;

[Authorize(Roles = "ChiefManager")]
[Authorize(Roles = "Manager")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin")]
public sealed class AdminController(ITeamService team) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> IndexAsync(CancellationToken token) => View("Index", await team.ReportAsync(token));

    [HttpGet("new")]
    public IActionResult Create() => View("Editor", new StaffInput());

    [HttpGet("{id}/edit")]
    public async Task<IActionResult> EditAsync(string id, CancellationToken token)
    {
        var staff = (await team.ReportAsync(token)).Staff.SingleOrDefault(row => row.Id == id && !row.IsChief && !row.Archived);
        if (staff is null) return NotFound();
        return View("Editor", new StaffInput { Login = staff.Login });
    }

    [HttpPost("new")]
    public Task<IActionResult> CreateAsync(StaffInput input, CancellationToken token) => SaveAsync(null, input, token);

    [HttpPost("{id}/edit")]
    public Task<IActionResult> EditAsync([FromRoute] string id, StaffInput input, CancellationToken token) => SaveAsync(id, input, token);

    private async Task<IActionResult> SaveAsync(string? id, StaffInput input, CancellationToken token)
    {
        if (id is null && string.IsNullOrWhiteSpace(input.Password)) ModelState.AddModelError("Password", "Введите пароль.");
        if (ModelState.IsValid)
        {
            var error = await team.SaveAsync(id, input.Login, input.Password, token);
            if (error is null)
            {
                TempData["TeamNotice"] = id is null ? "Менеджер добавлен." : "Изменения сохранены. Сотруднику нужно войти заново.";
                return Redirect("/admin/");
            }
            ModelState.AddModelError("", error);
        }
        return View("Editor", input);
    }

    [HttpPost("{id}/delete")]
    public async Task<IActionResult> DeleteAsync([FromRoute] string id, CancellationToken token)
    {
        TempData["TeamNotice"] = await team.RemoveAsync(id, token) ?? "Доступ удалён. История продаж сохранена.";
        return Redirect("/admin/");
    }
}
