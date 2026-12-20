using System.Buffers.Binary;
using Domain;

namespace AutoSalon.Web.Services;

/// <summary>Проверяет тип, размеры и структуру загружаемых изображений.</summary>
public static class ReviewImageValidator
{
    public const int MaximumBytes = 5 * 1024 * 1024;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static async Task<IReadOnlyList<(string Type, byte[] Content)>> ReadAsync(
        IReadOnlyList<IFormFile> files, CancellationToken cancellationToken)
    {
        if (files.Count > CustomerReview.MaximumPhotos) throw new InvalidDataException("Можно добавить до 5 фотографий.");
        var images = new List<(string, byte[])>();
        foreach (var file in files)
        {
            if (file.Length is < 1 or > MaximumBytes) throw new InvalidDataException("Размер фотографии должен быть до 5 МБ.");
            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream((int)file.Length);
            await stream.CopyToAsync(buffer, cancellationToken);
            var bytes = buffer.ToArray();
            var (type, width, height) = Identify(bytes);
            if (type is null || width is < 1 or > 8000 || height is < 1 or > 8000 || (long)width * height > 24_000_000)
                throw new InvalidDataException("Нужны статические JPEG, PNG или WebP до 8000 × 8000 и 24 мегапикселей.");
            images.Add((type, bytes));
        }
        return images;
    }

    private static (string? Type, int Width, int Height) Identify(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 45 && data[..8].SequenceEqual(PngSignature) &&
            data.Slice(12, 4).SequenceEqual("IHDR"u8) && BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8, 4)) == 13)
        {
            var position = 8;
            var hasImageData = false;
            while (position + 12 <= data.Length)
            {
                var size = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(position, 4));
                if (size > data.Length - position - 12) break;
                var kind = data.Slice(position + 4, 4);
                if (kind.SequenceEqual("acTL"u8)) return (null, 0, 0);
                if (kind.SequenceEqual("IDAT"u8) && size > 0) hasImageData = true;
                position += 12 + (int)size;
                if (kind.SequenceEqual("IEND"u8))
                {
                    if (size == 0 && hasImageData && position == data.Length)
                        return ("image/png", BinaryPrimitives.ReadInt32BigEndian(data.Slice(16, 4)),
                            BinaryPrimitives.ReadInt32BigEndian(data.Slice(20, 4)));
                    break;
                }
            }
        }

        if (data.Length >= 10 && data[0] == 0xff && data[1] == 0xd8 && data[2] == 0xff &&
            data[^2] == 0xff && data[^1] == 0xd9)
        {
            var position = 2;
            var width = 0;
            var height = 0;
            while (position + 4 <= data.Length && data[position] == 0xff)
            {
                while (position < data.Length && data[position] == 0xff) position++;
                if (position >= data.Length) break;
                var marker = data[position++];
                if (marker == 0xd9 || position + 2 > data.Length) break;
                var size = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position, 2));
                if (size < 2 || position + size > data.Length) break;
                if (marker == 0xda)
                {
                    if (width > 0 && height > 0 && position + size < data.Length - 2)
                        return ("image/jpeg", width, height);
                    break;
                }
                if (marker is >= 0xc0 and <= 0xcf && marker is not (0xc4 or 0xc8 or 0xcc) && size >= 8)
                {
                    width = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 5, 2));
                    height = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 3, 2));
                }
                position += size;
            }
        }

        if (data.Length >= 30 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8) &&
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4)) == data.Length - 8)
        {
            var position = 12;
            var width = 0;
            var height = 0;
            var hasImageData = false;
            while (position + 8 <= data.Length)
            {
                var kind = data.Slice(position, 4);
                var size = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(position + 4, 4));
                if (size > data.Length - position - 8) break;
                var start = position + 8;
                if (kind.SequenceEqual("ANIM"u8) || kind.SequenceEqual("ANMF"u8)) return (null, 0, 0);
                if (kind.SequenceEqual("VP8X"u8) && size >= 10)
                {
                    if ((data[start] & 2) != 0) return (null, 0, 0);
                    width = 1 + Read24(data.Slice(start + 4, 3));
                    height = 1 + Read24(data.Slice(start + 7, 3));
                }
                if (kind.SequenceEqual("VP8 "u8) && size >= 10 && data.Slice(start + 3, 3).SequenceEqual(new byte[] { 0x9d, 0x01, 0x2a }))
                {
                    hasImageData = true;
                    if (width == 0)
                    {
                        width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(start + 6, 2)) & 0x3fff;
                        height = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(start + 8, 2)) & 0x3fff;
                    }
                }
                if (kind.SequenceEqual("VP8L"u8) && size >= 5 && data[start] == 0x2f)
                {
                    var bits = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(start + 1, 4));
                    hasImageData = true;
                    if (width == 0) { width = (int)(bits & 0x3fff) + 1; height = (int)((bits >> 14) & 0x3fff) + 1; }
                }
                position = start + (int)size + ((int)size & 1);
            }
            if (position == data.Length && hasImageData) return ("image/webp", width, height);
        }
        return (null, 0, 0);
    }

    private static int Read24(ReadOnlySpan<byte> value) => value[0] | value[1] << 8 | value[2] << 16;
}
