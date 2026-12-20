using AutoSalon.Web.Models;
using AutoSalon.Web.Services;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web.Controllers;

/// <summary>Публикация и управление анонимными отзывами.</summary>
[Route("reviews")]
public sealed class ReviewsController(AutoSalonDbContext db, ReviewDevice device, TimeProvider clock) : Controller
{
    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("review-creation")]
    [RequestSizeLimit(27_000_000), RequestFormLimits(MultipartBodyLengthLimit = 27_000_000)]
    public async Task<IActionResult> Create([FromForm] ReviewInput input, CancellationToken cancellationToken)
    {
        var hash = device.GetHash(this.HttpContext);
        if (hash is null) return this.Failure("Обновите страницу и разрешите cookie для управления отзывом.", 403);
        if (await db.Reviews.AnyAsync(review => review.DeviceHash == hash, cancellationToken))
            return this.Failure("С этого устройства уже оставляли отзыв.", 409);
        if (!this.ModelState.IsValid) return this.ValidationFailure();
        try
        {
            var photos = await ReviewImageValidator.ReadAsync(input.Photos, cancellationToken);
            var recovery = ReviewRecoveryCode.Create();
            var review = new CustomerReview(hash, recovery.Hash, input.Name, input.Rating!.Value, input.Text!, clock.GetUtcNow().ToUnixTimeSeconds());
            foreach (var (type, content) in photos) review.AddPhoto(type, content);
            db.Reviews.Add(review);
            await db.SaveChangesAsync(cancellationToken);
            this.TempData["ReviewRecoveryCode"] = recovery.Code;
            return this.Success("Отзыв опубликован.");
        }
        catch (InvalidDataException exception) { return this.Failure(exception.Message); }
        catch (ArgumentException) { return this.Failure("Проверьте имя, оценку и текст отзыва."); }
        catch (DbUpdateException)
        {
            if (await db.Reviews.AsNoTracking().AnyAsync(review => review.DeviceHash == hash, cancellationToken))
                return this.Failure("С этого устройства уже оставляли отзыв.", 409);
            throw;
        }
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken, EnableRateLimiting("review-writes")]
    [RequestSizeLimit(27_000_000), RequestFormLimits(MultipartBodyLengthLimit = 27_000_000)]
    public async Task<IActionResult> Edit(int id, [FromForm] EditReviewInput input, CancellationToken cancellationToken)
    {
        var hash = device.GetHash(this.HttpContext);
        if (hash is null) return this.Failure("Для управления отзывом нужны cookie исходного браузера.", 403);
        var review = await db.Reviews.Include(item => item.Photos)
            .SingleOrDefaultAsync(item => item.Id == id && item.DeviceHash == hash && item.DeletedAt == null, cancellationToken);
        if (review is null) return this.Failure("Отзыв не найден.", 404);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        if (!review.CanEdit(now)) return this.Failure("Срок редактирования отзыва истёк.", 409);
        if (review.Version != input.Version) return this.Failure("Отзыв изменился. Обновите страницу.", 409);
        if (!this.ModelState.IsValid) return this.ValidationFailure();
        var remove = input.RemovePhotoIds.Distinct().ToArray();
        if (remove.Any(photoId => !review.Photos.Any(photo => photo.Id == photoId)) ||
            review.Photos.Count - remove.Length + input.Photos.Count > CustomerReview.MaximumPhotos)
            return this.Failure("Проверьте фотографии. В отзыве может быть до 5 фото.");
        try
        {
            var photos = await ReviewImageValidator.ReadAsync(input.Photos, cancellationToken);
            review.Edit(input.Name, input.Rating!.Value, input.Text!, now);
            foreach (var photoId in remove) review.RemovePhoto(photoId);
            foreach (var (type, content) in photos) review.AddPhoto(type, content);
            await db.SaveChangesAsync(cancellationToken);
            return this.Success("Изменения отзыва сохранены.");
        }
        catch (InvalidDataException exception) { return this.Failure(exception.Message); }
        catch (ArgumentException) { return this.Failure("Проверьте поля отзыва."); }
        catch (DbUpdateConcurrencyException) { return this.Failure("Отзыв изменился. Обновите страницу.", 409); }
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken, EnableRateLimiting("review-writes")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var hash = device.GetHash(this.HttpContext);
        if (hash is null) return this.Failure("Для удаления нужны cookie исходного браузера.", 403);
        var review = await db.Reviews.Include(item => item.Photos)
            .SingleOrDefaultAsync(item => item.Id == id && item.DeviceHash == hash && item.DeletedAt == null, cancellationToken);
        if (review is null) return this.Failure("Отзыв не найден.", 404);
        review.Delete(clock.GetUtcNow().ToUnixTimeSeconds());
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return this.Failure("Отзыв изменился. Обновите страницу.", 409); }
        return this.Success("Отзыв и его фотографии удалены.");
    }

    [HttpGet("photos/{id:int}")]
    public async Task<IActionResult> Photo(int id, CancellationToken cancellationToken)
    {
        var photo = await db.ReviewPhotos.AsNoTracking()
            .Where(item => item.Id == id && db.Reviews.Any(review => review.Id == item.ReviewId && review.DeletedAt == null))
            .Select(item => new { item.ContentType, item.Content }).SingleOrDefaultAsync(cancellationToken);
        if (photo is null) return this.NotFound();
        this.Response.Headers.CacheControl = "no-store";
        this.Response.Headers["X-Content-Type-Options"] = "nosniff";
        this.Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return this.File(photo.Content, photo.ContentType);
    }

    [HttpPost("delete-with-code"), ValidateAntiForgeryToken, EnableRateLimiting("review-writes")]
    public async Task<IActionResult> DeleteWithCode([FromForm] string? code, CancellationToken cancellationToken)
    {
        var hash = ReviewRecoveryCode.Hash(code?.Trim());
        if (hash is null) return this.Failure("Проверьте код удаления.");
        var review = await db.Reviews.Include(item => item.Photos)
            .SingleOrDefaultAsync(item => item.RecoveryHash == hash && item.DeletedAt == null, cancellationToken);
        if (review is null) return this.Failure("Отзыв с таким кодом не найден.", 404);
        review.Delete(clock.GetUtcNow().ToUnixTimeSeconds());
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return this.Failure("Отзыв изменился. Повторите попытку.", 409); }
        return this.Success("Отзыв и его фотографии удалены.");
    }

    private IActionResult ValidationFailure()
    {
        var message = this.ModelState.Values.SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage).FirstOrDefault(error => !string.IsNullOrWhiteSpace(error));
        return this.Failure(message ?? "Проверьте имя, оценку и текст отзыва.");
    }

    private bool WantsJson => this.Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    private IActionResult Failure(string message, int status = 400)
    {
        if (this.WantsJson) return this.StatusCode(status, new { message });
        this.TempData["ReviewNotice"] = message;
        return this.Redirect("/#reviews");
    }

    private IActionResult Success(string message)
    {
        this.TempData["ReviewNotice"] = message;
        return this.WantsJson ? this.Ok(new { message }) : this.Redirect("/#reviews");
    }
}
