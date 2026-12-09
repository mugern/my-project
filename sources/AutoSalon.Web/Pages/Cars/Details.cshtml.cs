using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Pages.Cars;

public sealed class DetailsModel(AutoSalonDbContext db, VehiclePhotoStorage photoStorage) : PageModel
{
    public Vehicle? Vehicle { get; private set; }
    public IReadOnlyList<string> PhotoUrls { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (Vehicle is not null)
        {
            PhotoUrls = photoStorage.GetPhotoUrls(id);
            if (PhotoUrls.Count == 0) PhotoUrls = [$"/images/cars/{(id is >= 1 and <= 6 ? id : 1)}.jpg"];
        }
        return Vehicle is null ? NotFound() : Page();
    }
}
