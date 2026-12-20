using Application.Abstractions;
using Application.Sales;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Sales;

/// <summary>Атомарно завершает бронь и создаёт одну запись продажи.</summary>
public sealed class PurchaseSaleCompletionService(AutoSalonDbContext db, IClock clock) : IPurchaseSaleCompletionService
{
    public async Task<PurchaseSaleCompletionResult> CompleteAsync(
        int requestId,
        string managerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request is null) return new PurchaseSaleCompletionResult(PurchaseSaleCompletionStatus.RequestNotFound);
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken);
        if (vehicle is null) return new PurchaseSaleCompletionResult(PurchaseSaleCompletionStatus.RequestNotFound);
        var otherNewRequests = await db.PurchaseRequests
            .Where(item => item.VehicleId == vehicle.Id && item.Id != request.Id && item.Status == RequestStatus.New)
            .ToListAsync(cancellationToken);

        try
        {
            request.CompleteSale(vehicle);
            // MarkSold also closes new requests already loaded by EF relationship fixup.
            foreach (var otherRequest in otherNewRequests.Where(item => item.Status == RequestStatus.New))
            {
                otherRequest.Cancel(vehicle);
            }

            var sale = Sale.Create(vehicle.Id, request, clock.UtcNow, managerId);
            db.Sales.Add(sale);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new PurchaseSaleCompletionResult(
                PurchaseSaleCompletionStatus.Completed,
                sale.Id,
                sale.AmountKopecks,
                otherNewRequests.Count);
        }
        catch (InvalidOperationException)
        {
            return new PurchaseSaleCompletionResult(PurchaseSaleCompletionStatus.InvalidState);
        }
        catch (DbUpdateException)
        {
            return new PurchaseSaleCompletionResult(PurchaseSaleCompletionStatus.ConcurrencyConflict);
        }
    }
}
