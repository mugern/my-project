using System.ComponentModel.DataAnnotations;
using Domain;

namespace AutoSalon.Web.Models;

public class ReviewInput
{
    [StringLength(60, ErrorMessage = "Имя должно содержать не более 60 символов.")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Выберите оценку."), Range(1, 5, ErrorMessage = "Выберите оценку от 1 до 5.")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "Напишите отзыв."), StringLength(CustomerReview.MaximumTextLength, ErrorMessage = "Отзыв не должен превышать 1000 символов.")]
    public string? Text { get; set; }

    public List<IFormFile> Photos { get; set; } = [];
}

public sealed class EditReviewInput : ReviewInput
{
    [Range(1, int.MaxValue)]
    public int Version { get; set; }
    public List<int> RemovePhotoIds { get; set; } = [];
}

public sealed record ReviewDisplay(int Id, string Name, int Rating, string Text, long CreatedAt,
    long? UpdatedAt, int Version, bool IsOwn, bool CanEdit, IReadOnlyList<int> PhotoIds);
public sealed record ReviewFormFields(ReviewDisplay? Review);
public sealed record ReviewSection(IReadOnlyList<ReviewDisplay> Items, int Page, int PageCount, bool HasSubmitted, IReadOnlyDictionary<int, int> Ratings)
{
    public static ReviewSection Empty { get; } = new([], 1, 1, false, new Dictionary<int, int>());
    public int Total => Ratings.Values.Sum();
    public double Average => Total == 0 ? 0 : Ratings.Sum(pair => (double)pair.Key * pair.Value) / Total;
}
