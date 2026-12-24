using Application.Requests;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Requests;

/// <summary>Изменяет заявку и автомобиль в общей транзакции.</summary>
public sealed class PurchaseRequestTransitionService(AutoSalonDbContext context) : IPurchaseRequestTransitionService
{
    public Task<PurchaseRequestTransitionResult> ConfirmAsync(int id, CancellationToken cancellationToken) =>
        this.ChangeAsync(id, true, cancellationToken);

    public Task<PurchaseRequestTransitionResult> CancelAsync(int id, CancellationToken cancellationToken) =>
        this.ChangeAsync(id, false, cancellationToken);

    private async Task<PurchaseRequestTransitionResult> ChangeAsync(int id, bool confirm, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var request = await context.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (request is null) return new(false, false);
        var vehicle = await context.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return new(false, false);
        try
        {
            if (confirm) request.Confirm(vehicle);
            else request.Cancel(vehicle);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(true, true, request.Status, vehicle.Status, request.AgreedPriceKopecks);
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException)
        {
            return new(true, false);
        }
    }
}
