using Domain;

namespace Domain.Tests;

public sealed class CustomerReviewTests
{
    [Test]
    public void EditExpiresAfterSevenDaysAndDeleteAlwaysWorks()
    {
        var review = new CustomerReview(new string('A', 64), new string('B', 64), "  Анна  ", 5, "  Хорошо  ", 100);
        Assert.That(review.Name, Is.EqualTo("Анна"));
        Assert.That(review.Text, Is.EqualTo("Хорошо"));
        review.Edit(null, 4, "Обновлено", 100 + CustomerReview.EditPeriodSeconds - 1);
        Assert.That(review.Name, Is.EqualTo("Гость"));
        Assert.That(review.CanEdit(100 + CustomerReview.EditPeriodSeconds), Is.False);
        Assert.Throws<InvalidOperationException>(() => review.Edit(null, 3, "Поздно", 100 + CustomerReview.EditPeriodSeconds));
        review.Delete(100 + CustomerReview.EditPeriodSeconds + 1);
        Assert.That(review.Text, Is.Null);
        Assert.That(review.Rating, Is.Null);
        Assert.That(review.Name, Is.Null);
        Assert.That(review.DeletedAt, Is.Not.Null);
        Assert.That(review.CanEdit(101), Is.False);
    }

    [Test]
    public void RejectsInvalidRatingAndText()
    {
        var hash = new string('A', 64);
        Assert.Throws<ArgumentOutOfRangeException>(() => new CustomerReview(hash, hash, null, 0, "Текст", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CustomerReview(hash, hash, null, 6, "Текст", 1));
        Assert.Throws<ArgumentException>(() => new CustomerReview(hash, hash, null, 5, " ", 1));
        Assert.Throws<ArgumentException>(() => new CustomerReview(hash, hash, null, 5, new string('a', 1001), 1));
    }
}
