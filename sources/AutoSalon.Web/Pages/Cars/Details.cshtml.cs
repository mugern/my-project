using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Pages.Cars;

public sealed class DetailsModel(AutoSalonDbContext db) : PageModel
{
    public Vehicle? Vehicle { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return Vehicle is null ? NotFound() : Page();
    }
}
