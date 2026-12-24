using Application.Persistence;
using AutoSalon.Web.Models;
using Domain;

namespace AutoSalon.Web.Services;

public sealed class ReviewReader(IReviewRepository reviews, TimeProvider clock)
{
    public async Task<ReviewSection> ReadAsync(string deviceHash, int page, CancellationToken cancellationToken)
    {
        var result = await reviews.ReadPageAsync(deviceHash, page, cancellationToken);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var items = result.Items.Select(row => new ReviewDisplay(row.Id, row.Name, row.Rating, row.Text,
            row.CreatedAt, row.UpdatedAt, row.Version, row.IsOwn,
            row.IsOwn && now >= row.CreatedAt && now - row.CreatedAt < CustomerReview.EditPeriodSeconds,
            row.PhotoIds)).ToArray();
        return new ReviewSection(items, result.Page, result.PageCount, result.HasSubmitted, result.Ratings);
    }
}
