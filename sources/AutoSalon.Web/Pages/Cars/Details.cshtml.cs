using Domain;
using Application.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Pages.Cars;

public sealed class DetailsModel(IVehicleRepository vehicles, VehiclePhotoStorage photoStorage) : PageModel
{
    public Vehicle? Vehicle { get; private set; }
    public IReadOnlyList<string> PhotoUrls { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Vehicle = await vehicles.GetReadOnlyAsync(id, cancellationToken);
        if (Vehicle is not null)
        {
            PhotoUrls = photoStorage.GetGallery(Vehicle);
        }
        return Vehicle is null ? NotFound() : Page();
    }
}
