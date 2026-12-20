namespace Domain;

/// <summary>Отзыв посетителя, связанный с анонимным идентификатором устройства.</summary>
public sealed class CustomerReview
{
    public const int MaximumTextLength = 1000;
    public const int MaximumPhotos = 5;
    public const long EditPeriodSeconds = 7 * 24 * 60 * 60;
    private readonly List<ReviewPhoto> photos = [];

    private CustomerReview() { }

    /// <summary>Создаёт отзыв с начальным временем публикации.</summary>
    public CustomerReview(string deviceHash, string recoveryHash, string? name, int rating, string text, long now)
    {
        if (deviceHash.Length != 64 || deviceHash.Any(c => !char.IsAsciiHexDigit(c)))
            throw new ArgumentException("Некорректный идентификатор устройства.", nameof(deviceHash));
        if (recoveryHash.Length != 64 || recoveryHash.Any(c => !char.IsAsciiHexDigit(c)))
            throw new ArgumentException("Некорректный код удаления.", nameof(recoveryHash));
        this.DeviceHash = deviceHash;
        this.RecoveryHash = recoveryHash;
        this.CreatedAt = now;
        this.SetContent(name, rating, text);
        this.Version = 1;
    }

    public int Id { get; private set; }
    public string DeviceHash { get; private set; } = null!;
    public string? RecoveryHash { get; private set; }
    public string? Name { get; private set; }
    public int? Rating { get; private set; }
    public string? Text { get; private set; }
    public long CreatedAt { get; private set; }
    public long? UpdatedAt { get; private set; }
    public long? DeletedAt { get; private set; }
    public int Version { get; private set; }
    public IReadOnlyCollection<ReviewPhoto> Photos => this.photos.AsReadOnly();

    public bool CanEdit(long now) => this.DeletedAt is null && now >= this.CreatedAt && now - this.CreatedAt < EditPeriodSeconds;

    /// <summary>Изменяет отзыв в течение семи суток после публикации.</summary>
    public void Edit(string? name, int rating, string text, long now)
    {
        if (!this.CanEdit(now)) throw new InvalidOperationException("Срок редактирования отзыва истёк.");
        this.SetContent(name, rating, text);
        this.UpdatedAt = now;
        this.Version++;
    }

    public void AddPhoto(string contentType, byte[] content)
    {
        if (this.DeletedAt is not null || this.photos.Count >= MaximumPhotos)
            throw new InvalidOperationException("Превышено допустимое число фотографий.");
        this.photos.Add(new ReviewPhoto(contentType, content));
    }

    public void RemovePhoto(int id)
    {
        var photo = this.photos.SingleOrDefault(item => item.Id == id)
            ?? throw new ArgumentException("Фотография не найдена.", nameof(id));
        this.photos.Remove(photo);
    }

    /// <summary>Удаляет содержимое, сохраняя только отметку об использовании устройства.</summary>
    public void Delete(long now)
    {
        if (this.DeletedAt is not null) return;
        this.Name = null;
        this.Rating = null;
        this.Text = null;
        this.RecoveryHash = null;
        this.UpdatedAt = null;
        this.photos.Clear();
        this.DeletedAt = now;
        this.Version++;
    }

    private void SetContent(string? name, int rating, string text)
    {
        var cleanName = string.IsNullOrWhiteSpace(name) ? "Гость" : name.Trim();
        var cleanText = text?.Trim() ?? string.Empty;
        if (cleanName.Length > 60) throw new ArgumentException("Имя не должно превышать 60 символов.", nameof(name));
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating));
        if (cleanText.Length is < 1 or > MaximumTextLength)
            throw new ArgumentException("Отзыв должен содержать от 1 до 1000 символов.", nameof(text));
        this.Name = cleanName;
        this.Rating = rating;
        this.Text = cleanText;
    }
}

/// <summary>Фотография, приложенная к отзыву.</summary>
public sealed class ReviewPhoto
{
    private ReviewPhoto() { }

    internal ReviewPhoto(string contentType, byte[] content)
    {
        if (contentType is not ("image/jpeg" or "image/png" or "image/webp") || content.Length is < 1 or > 5 * 1024 * 1024)
            throw new ArgumentException("Недопустимая фотография.");
        this.ContentType = contentType;
        this.Content = content;
    }

    public int Id { get; private set; }
    public int ReviewId { get; private set; }
    public string ContentType { get; private set; } = null!;
    public byte[] Content { get; private set; } = [];
}
