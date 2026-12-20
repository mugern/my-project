using AutoSalon.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

public sealed class VehiclePhotoStorageTests
{
    [Test]
    public async Task UpdateGalleryKeepsSelectedPhotosAndAddsValidatedUploads()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var storage = new VehiclePhotoStorage(new TestEnvironment { WebRootPath = root });
            using var stream = new MemoryStream([0xff, 0xd8, 0xff, 0xe0, 0, 0, 0, 0, 0, 0, 0, 0]);
            var file = new FormFile(stream, 0, stream.Length, "photos", "photo.jpg");
            var validated = await storage.ValidateAsync([file], CancellationToken.None);
            await storage.SaveAsync(8, validated, CancellationToken.None);
            var original = storage.GetStoredGallery(8).Single();

            stream.Position = 0;
            await storage.UpdateGalleryAsync(8, [original], validated, CancellationToken.None);
            var updated = storage.GetStoredGallery(8);
            Assert.That(updated.Count, Is.EqualTo(2));

            Assert.ThrowsAsync<InvalidDataException>(() =>
                storage.UpdateGalleryAsync(8, ["/uploads/vehicles/9/unknown.jpg"], [], CancellationToken.None));
            Assert.That(storage.GetStoredGallery(8).Count, Is.EqualTo(2));
            await storage.UpdateGalleryAsync(8, [], [], CancellationToken.None);
            Assert.That(storage.GetStoredGallery(8), Is.Empty);
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
