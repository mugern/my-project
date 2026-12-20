using Microsoft.AspNetCore.Hosting;

namespace AutoSalon.Web.Services;

/// <summary>Проверяет и сохраняет локальные фотографии автомобилей.</summary>
public sealed class VehiclePhotoStorage(IWebHostEnvironment environment)
{
    private static readonly SemaphoreSlim GalleryLock = new(1, 1);
    public const int MaximumPhotos = 10;
    public const long MaximumPhotoSize = 8 * 1024 * 1024;

    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public async Task<IReadOnlyList<(IFormFile File, string Extension)>> ValidateAsync(
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var selected = files.Where(file => file is { Length: > 0 }).ToArray();
        if (selected.Length > MaximumPhotos)
            throw new InvalidDataException($"Можно загрузить не более {MaximumPhotos} фотографий за раз.");

        var valid = new List<(IFormFile, string)>(selected.Length);
        foreach (var file in selected)
        {
            if (file.Length > MaximumPhotoSize)
                throw new InvalidDataException("Размер одной фотографии не должен превышать 8 МБ.");

            await using var stream = file.OpenReadStream();
            var header = new byte[12];
            var read = await stream.ReadAsync(header, cancellationToken);
            var extension = DetectExtension(header.AsSpan(0, read));
            if (extension is null)
                throw new InvalidDataException("Поддерживаются только фотографии JPEG, PNG и WebP.");
            valid.Add((file, extension));
        }

        return valid;
    }

    public async Task SaveAsync(
        int vehicleId,
        IReadOnlyList<(IFormFile File, string Extension)> photos,
        CancellationToken cancellationToken)
    {
        if (photos.Count == 0) return;

        var root = Path.Combine(environment.WebRootPath, "uploads", "vehicles");
        Directory.CreateDirectory(root);
        var staging = Path.Combine(root, $".{vehicleId}-{Guid.NewGuid():N}");
        var target = Path.Combine(root, vehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Directory.CreateDirectory(staging);
        try
        {
            for (var index = 0; index < photos.Count; index++)
            {
                var (file, extension) = photos[index];
                var path = Path.Combine(staging, $"{index + 1:D2}-{Guid.NewGuid():N}{extension}");
                await using var output = File.Create(path);
                await file.CopyToAsync(output, cancellationToken);
            }

            Directory.CreateDirectory(target);
            foreach (var file in Directory.EnumerateFiles(staging))
                File.Move(file, Path.Combine(target, Path.GetFileName(file)));
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        }
    }

    public IReadOnlyList<string> GetStoredGallery(int vehicleId) => GetPhotoUrls(vehicleId);

    public async Task UpdateGalleryAsync(int vehicleId, IReadOnlyCollection<string> keep,
        IReadOnlyList<(IFormFile File, string Extension)> uploads, CancellationToken cancellationToken)
    {
        await GalleryLock.WaitAsync(cancellationToken);
        try
        {
            var existing = GetPhotoUrls(vehicleId);
            if (keep.Distinct().Count() != keep.Count || keep.Any(url => !existing.Contains(url)))
                throw new InvalidDataException("Список фотографий изменился. Обновите страницу.");
            if (keep.Count + uploads.Count > MaximumPhotos)
                throw new InvalidDataException("В карточке может быть не более 10 фотографий.");

            var root = Path.Combine(environment.WebRootPath, "uploads", "vehicles");
            Directory.CreateDirectory(root);
            var target = Path.Combine(root, vehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var staging = Path.Combine(root, $".edit-{Guid.NewGuid():N}");
            var backup = Path.Combine(root, $".backup-{Guid.NewGuid():N}");
            Directory.CreateDirectory(staging);
            try
            {
                var index = 0;
                foreach (var url in existing.Where(keep.Contains))
                {
                    var source = Path.Combine(target, Path.GetFileName(url));
                    File.Copy(source, Path.Combine(staging, $"{++index:D2}-{Guid.NewGuid():N}{Path.GetExtension(source)}"));
                }
                foreach (var (file, extension) in uploads)
                {
                    await using var output = File.Create(Path.Combine(staging, $"{++index:D2}-{Guid.NewGuid():N}{extension}"));
                    await file.CopyToAsync(output, cancellationToken);
                }
                if (Directory.Exists(target)) Directory.Move(target, backup);
                try { Directory.Move(staging, target); }
                catch
                {
                    if (Directory.Exists(backup)) Directory.Move(backup, target);
                    throw;
                }
                if (Directory.Exists(backup)) Directory.Delete(backup, recursive: true);
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            }
        }
        finally { GalleryLock.Release(); }
    }

    public IReadOnlyList<string> GetGallery(Domain.Vehicle vehicle)
    {
        var photos = GetPhotoUrls(vehicle.Id);
        return photos.Count > 0 ? photos : [DemoCatalog.PhotoFor(vehicle.Vin)];
    }

    private IReadOnlyList<string> GetPhotoUrls(int vehicleId)
    {
        var directory = Path.Combine(environment.WebRootPath, "uploads", "vehicles", vehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!Directory.Exists(directory)) return [];

        return Directory.EnumerateFiles(directory)
            .Where(file => Path.GetExtension(file) is ".jpg" or ".png" or ".webp")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .Select(file => $"/uploads/vehicles/{vehicleId}/{Path.GetFileName(file)}")
            .ToArray();
    }

    private static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ".jpg";
        if (header.Length >= PngSignature.Length && header[..PngSignature.Length].SequenceEqual(PngSignature)) return ".png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
