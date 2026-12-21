using Microsoft.AspNetCore.Mvc;

namespace AutoSalon.Web.Controllers;

/// <summary>Проверка доступности веб-приложения.</summary>
[ApiController]
[Route("api/status")]
public sealed class StatusController : ControllerBase
{
    /// <summary>Возвращает название и состояние сервиса.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new { service = "Автосалон", status = "ready" });
}
