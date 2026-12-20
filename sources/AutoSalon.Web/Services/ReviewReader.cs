using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Services;

public sealed class ReviewReader(AutoSalonDbContext db, TimeProvider clock)
{
    private const int PageSize = 10;

    public async Task<ReviewSection> ReadAsync(string deviceHash, int page, CancellationToken cancellationToken)
    {
        var hasSubmitted = await db.Reviews.AnyAsync(review => review.DeviceHash == deviceHash, cancellationToken);
        var query = db.Reviews.AsNoTracking().Where(review => review.DeletedAt == null);
        var count = await query.CountAsync(cancellationToken);
        var pageCount = Math.Max(1, (count + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, pageCount);
        var rows = await query.OrderByDescending(review => review.DeviceHash == deviceHash)
            .ThenByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(review => new { review.Id, review.Name, review.Rating, review.Text, review.CreatedAt,
                review.UpdatedAt, review.Version, IsOwn = review.DeviceHash == deviceHash })
            .ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Id).ToArray();
        var photos = await db.ReviewPhotos.AsNoTracking().Where(photo => ids.Contains(photo.ReviewId))
            .OrderBy(photo => photo.Id).Select(photo => new { photo.Id, photo.ReviewId }).ToListAsync(cancellationToken);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var items = rows.Select(row => new ReviewDisplay(row.Id, row.Name!, row.Rating!.Value, row.Text!,
            row.CreatedAt, row.UpdatedAt, row.Version, row.IsOwn,
            row.IsOwn && now >= row.CreatedAt && now - row.CreatedAt < CustomerReview.EditPeriodSeconds,
            photos.Where(photo => photo.ReviewId == row.Id).Select(photo => photo.Id).ToArray())).ToArray();
        return new ReviewSection(items, page, pageCount, hasSubmitted);
    }
}
