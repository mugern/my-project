using Application.Persistence;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>Запросы к заявкам.</summary>
public sealed class PurchaseRequestRepository(AutoSalonDbContext context)
    : Repository<PurchaseRequest>(context), IPurchaseRequestRepository
{
    public Task<PurchaseRequest?> GetDetailsAsync(int id, CancellationToken cancellationToken) =>
        this.Entities.AsNoTracking().Include(request => request.Vehicle)
            .SingleOrDefaultAsync(request => request.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PurchaseRequest>> ListDetailsAsync(CancellationToken cancellationToken)
    {
        var items = await this.Entities.AsNoTracking().Include(request => request.Vehicle).ToListAsync(cancellationToken);
        // SQLite не поддерживает сортировку DateTimeOffset на стороне сервера.
        return items.OrderByDescending(request => request.CreatedAtUtc).ThenByDescending(request => request.Id).ToArray();
    }
}

/// <summary>Запросы к журналу продаж.</summary>
public sealed class SaleRepository(AutoSalonDbContext context) : Repository<Sale>(context), ISaleRepository
{
    public Task<Sale?> GetReadOnlyAsync(int id, CancellationToken cancellationToken) =>
        this.Entities.AsNoTracking().SingleOrDefaultAsync(sale => sale.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Sale>> ListDetailsAsync(CancellationToken cancellationToken)
    {
        var items = await this.Entities.AsNoTracking().Include(sale => sale.Vehicle)
            .Include(sale => sale.PurchaseRequest).ToListAsync(cancellationToken);
        // SQLite не поддерживает сортировку DateTimeOffset на стороне сервера.
        return items.OrderByDescending(sale => sale.SoldAtUtc).ThenByDescending(sale => sale.Id).ToArray();
    }
}

/// <summary>Запросы к отзывам с ограничением доступа по устройству или коду.</summary>
public sealed class ReviewRepository(AutoSalonDbContext context) : Repository<CustomerReview>(context), IReviewRepository
{
    public Task<bool> HasDeviceAsync(string deviceHash, CancellationToken cancellationToken) =>
        this.Entities.AnyAsync(review => review.DeviceHash == deviceHash && review.DeletedAt == null, cancellationToken);

    public Task<CustomerReview?> GetOwnedAsync(int id, string deviceHash, CancellationToken cancellationToken) =>
        this.Entities.Include(review => review.Photos)
            .SingleOrDefaultAsync(review => review.Id == id && review.DeviceHash == deviceHash && review.DeletedAt == null, cancellationToken);

    public Task<CustomerReview?> GetByRecoveryHashAsync(string hash, CancellationToken cancellationToken) =>
        this.Entities.Include(review => review.Photos)
            .SingleOrDefaultAsync(review => review.RecoveryHash == hash && review.DeletedAt == null, cancellationToken);

    public async Task<ReviewPage> ReadPageAsync(string deviceHash, int page, CancellationToken cancellationToken)
    {
        const int pageSize = 10;
        var hasSubmitted = await this.HasDeviceAsync(deviceHash, cancellationToken);
        var query = this.Entities.AsNoTracking().Where(review => review.DeletedAt == null);
        var ratings = await query.GroupBy(review => review.Rating!.Value)
            .Select(group => new { Stars = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Stars, row => row.Count, cancellationToken);
        var count = ratings.Values.Sum();
        var pageCount = Math.Max(1, (count + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pageCount);
        var rows = await query.OrderByDescending(review => review.DeviceHash == deviceHash)
            .ThenByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(review => new { review.Id, review.Name, review.Rating, review.Text, review.CreatedAt,
                review.UpdatedAt, review.Version, IsOwn = review.DeviceHash == deviceHash })
            .ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Id).ToArray();
        var photos = await this.Context.ReviewPhotos.AsNoTracking().Where(photo => ids.Contains(photo.ReviewId))
            .OrderBy(photo => photo.Id).Select(photo => new { photo.Id, photo.ReviewId }).ToListAsync(cancellationToken);
        var items = rows.Select(row => new ReviewSummary(row.Id, row.Name!, row.Rating!.Value, row.Text!,
            row.CreatedAt, row.UpdatedAt, row.Version, row.IsOwn,
            photos.Where(photo => photo.ReviewId == row.Id).Select(photo => photo.Id).ToArray())).ToArray();
        return new ReviewPage(items, page, pageCount, hasSubmitted, ratings);
    }
}

/// <summary>Запросы к фотографиям опубликованных отзывов.</summary>
public sealed class ReviewPhotoRepository(AutoSalonDbContext context) : Repository<ReviewPhoto>(context), IReviewPhotoRepository
{
    public Task<ReviewPhoto?> GetPublishedAsync(int id, CancellationToken cancellationToken) =>
        this.Entities.AsNoTracking().Where(photo => photo.Id == id &&
            this.Context.Reviews.Any(review => review.Id == photo.ReviewId && review.DeletedAt == null))
            .SingleOrDefaultAsync(cancellationToken);
}
