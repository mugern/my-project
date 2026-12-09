using Application.Abstractions;
using Application.Requests;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Requests;

/// <summary>Атомарно регистрирует обращение с проверкой версии автомобиля.</summary>
public sealed class PurchaseRequestSubmissionService(AutoSalonDbContext db, IClock clock) : IPurchaseRequestSubmissionService
{
    public async Task<PurchaseRequestSubmissionResult> SubmitAsync(
        int vehicleId,
        string customerName,
        string customerPhone,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == vehicleId, cancellationToken);
        if (vehicle is null)
        {
            return new PurchaseRequestSubmissionResult(PurchaseRequestSubmissionStatus.VehicleNotFound);
        }

        try
        {
            vehicle.RegisterPurchaseRequest();
        }
        catch (InvalidOperationException)
        {
            return new PurchaseRequestSubmissionResult(PurchaseRequestSubmissionStatus.VehicleUnavailable);
        }

        var request = PurchaseRequest.Create(vehicle.Id, customerName, customerPhone, clock.UtcNow);
        db.PurchaseRequests.Add(request);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new PurchaseRequestSubmissionResult(PurchaseRequestSubmissionStatus.Created, request.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new PurchaseRequestSubmissionResult(PurchaseRequestSubmissionStatus.ConcurrencyConflict);
        }
    }
}
