using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Integration.Tests;

public sealed class ReviewWebTests
{
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/aX8AAAAASUVORK5CYII=");

    [Test]
    public async Task StatisticsCoverAllPagesAndExcludeDeletedReviews()
    {
        using var factory = new ReviewFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
        for (int i = 1; i <= 12; i++)
        {
            var review = new Domain.CustomerReview(i.ToString("x64"), (i + 12).ToString("x64"), null,
                i <= 10 ? 5 : 1, "Проверка", 100 + i);
            if (i == 12) review.Delete(200);
            db.Reviews.Add(review);
        }
        await db.SaveChangesAsync();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/?reviewPage=2"));
        Assert.That(html, Does.Contain("<strong>4,6</strong>").And.Contain("Всего отзывов <b>11</b>"));
        Assert.That(html, Does.Contain("max=\"11\" value=\"10\"").And.Contain("max=\"11\" value=\"1\""));
    }

    [Test]
    public async Task ReviewFormsIncludeUploadProgress()
    {
        using var factory = new ReviewFactory();
        using var client = factory.CreateClient();
        var page = await client.GetStringAsync("/");
        Assert.That(WebUtility.HtmlDecode(page), Does.Contain("Опубликовать отзыв"));
        Assert.That(page, Does.Contain("data-review-progress tabindex=\"-1\" hidden"));
        Assert.That(page, Does.Contain("<progress max=\"100\" value=\"0\""));
        Assert.That(page, Does.Contain("data-review-progress-status"));

        using var create = Form(Token(page), 5, "Хороший выбор", Png);
        Assert.That((await Post(client, "/reviews", create)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        page = await client.GetStringAsync("/");
        Assert.That(Regex.Matches(page, "data-review-progress tabindex=").Count, Is.EqualTo(1));
        Assert.That(WebUtility.HtmlDecode(page), Does.Contain("Сохранить"));
    }

    [Test]
    public async Task ReviewsAreOwnedByDeviceAndCanBeDeletedAfterEditWindow()
    {
        using var factory = new ReviewFactory();
        using var owner = factory.CreateClient();
        using var stranger = factory.CreateClient();
        var page = await owner.GetStringAsync("/");
        Assert.That(page, Does.Contain("action=\"/reviews\""));
        var token = Token(page);
        var otherToken = Token(await stranger.GetStringAsync("/"));
        using var create = Form(token, 5, "Хороший выбор", Png);
        Assert.That((await Post(owner, "/reviews", create)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var duplicate = Form(token, 4, "Повтор");
        Assert.That((await Post(owner, "/reviews", duplicate)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

        page = await owner.GetStringAsync("/");
        Assert.That(WebUtility.HtmlDecode(page), Does.Contain("Хороший выбор"));
        Assert.That(page, Does.Contain("Ваш отзыв").Or.Contain("&#x412;"));
        int reviewId;
        int photoId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            var review = await db.Reviews.AsNoTracking().Include(item => item.Photos).SingleAsync();
            reviewId = review.Id;
            photoId = review.Photos.Single().Id;
        }
        var photo = await stranger.GetAsync($"/reviews/photos/{photoId}");
        Assert.That(photo.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(photo.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
        using var denied = Form(otherToken, 2, "Чужой отзыв", version: 1);
        Assert.That((await Post(stranger, $"/reviews/{reviewId}/edit", denied)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        using var edit = Form(token, 4, "Обновлённый отзыв", Png, version: 1);
        edit.Add(new StringContent(photoId.ToString()), "RemovePhotoIds");
        Assert.That((await Post(owner, $"/reviews/{reviewId}/edit", edit)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await owner.GetAsync($"/reviews/photos/{photoId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        using var stale = Form(token, 3, "Старая версия", version: 1);
        Assert.That((await Post(owner, $"/reviews/{reviewId}/edit", stale)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        factory.Clock.Now = factory.Clock.Now.AddDays(7);
        using var late = Form(token, 3, "Поздно", version: 2);
        Assert.That((await Post(owner, $"/reviews/{reviewId}/edit", late)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using var deletion = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token });
        Assert.That((await Post(owner, $"/reviews/{reviewId}/delete", deletion)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var afterDelete = Form(token, 5, "Ещё раз");
        Assert.That((await Post(owner, "/reviews", afterDelete)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var repeated = Form(token, 2, "Повтор");
        Assert.That((await Post(owner, "/reviews", repeated)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            var review = await db.Reviews.AsNoTracking().SingleAsync(item => item.DeletedAt != null);
            Assert.That(review.Text, Is.Null);
            Assert.That(review.Name, Is.Null);
            Assert.That(await db.ReviewPhotos.CountAsync(), Is.Zero);
        }
    }

    [Test]
    public async Task PublishedPhotosRenderAsAnAccessibleGallery()
    {
        using var factory = new ReviewFactory();
        using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            var review = new Domain.CustomerReview(new string('A', 64), new string('B', 64), "Гость", 5, "Фотографии", 1_800_000_000);
            review.AddPhoto("image/png", Png);
            review.AddPhoto("image/png", Png);
            db.Reviews.Add(review);
            await db.SaveChangesAsync();
        }
        var page = await client.GetStringAsync("/");
        Assert.That(page, Does.Contain("data-review-gallery"));
        Assert.That(page, Does.Contain("data-review-cover"));
        Assert.That(Regex.Matches(page, "data-review-thumb").Count, Is.EqualTo(2));
        Assert.That(page, Does.Contain("id=\"review-photo-dialog\""));
        Assert.That(page, Does.Contain("data-lightbox-zoom"));
    }

    [Test]
    public async Task RecoveryCodeDeletesWithoutOriginalCookie()
    {
        using var factory = new ReviewFactory();
        using var owner = factory.CreateClient();
        using var replacement = factory.CreateClient();
        var token = Token(await owner.GetStringAsync("/"));
        using var create = Form(token, 5, "Отзыв с кодом", Png);
        Assert.That((await Post(owner, "/reviews", create)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var result = await owner.GetStringAsync("/");
        var code = Regex.Match(result, "<code>([A-Za-z0-9_-]{43})</code>").Groups[1].Value;
        Assert.That(code, Has.Length.EqualTo(43));
        Assert.That(await owner.GetStringAsync("/"), Does.Not.Contain(code));
        var replacementToken = Token(await replacement.GetStringAsync("/"));
        factory.Clock.Now = factory.Clock.Now.AddDays(30);
        using var deletion = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = replacementToken, ["code"] = code,
        });
        Assert.That((await Post(replacement, "/reviews/delete-with-code", deletion)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
        var review = await db.Reviews.AsNoTracking().SingleAsync();
        Assert.That(review.RecoveryHash, Is.Null);
        using var again = Form(token, 4, "После удаления по коду");
        Assert.That((await Post(owner, "/reviews", again)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await db.ReviewPhotos.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task InvalidContentAndMissingAntiforgeryAreRejected()
    {
        using var factory = new ReviewFactory();
        using var client = factory.CreateClient();
        var token = Token(await client.GetStringAsync("/"));
        using var invalidRating = Form(token, 6, "Текст");
        Assert.That((await Post(client, "/reviews", invalidRating)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var longText = Form(token, 5, new string('a', 1001));
        Assert.That((await Post(client, "/reviews", longText)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var fakeImage = Form(token, 5, "Текст", "<svg>bad</svg>"u8.ToArray());
        Assert.That((await Post(client, "/reviews", fakeImage)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var noToken = Form("", 5, "Текст");
        Assert.That((await Post(client, "/reviews", noToken)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.That(match.Success, Is.True);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static MultipartFormDataContent Form(string token, int rating, string text, byte[]? photo = null, int? version = null)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(token), "__RequestVerificationToken");
        form.Add(new StringContent(rating.ToString()), "Rating");
        form.Add(new StringContent(text), "Text");
        if (version.HasValue) form.Add(new StringContent(version.Value.ToString()), "Version");
        if (photo is not null)
        {
            var image = new ByteArrayContent(photo);
            image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(image, "Photos", "photo.png");
        }
        return form;
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string path, HttpContent content)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client.SendAsync(request);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        public override DateTimeOffset GetUtcNow() => this.Now;
    }

    private sealed class ReviewFactory : WebApplicationFactory<AutoSalon.Web.Program>
    {
        private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"autosalon-reviews-{Guid.NewGuid():N}.db");
        public TestClock Clock { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Catalog:SeedDemo"] = "false", ["ConnectionStrings:AutoSalonLocal"] = $"Data Source={this.databasePath};Foreign Keys=True",
            }));
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(this.Clock));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && File.Exists(this.databasePath))
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                File.Delete(this.databasePath);
            }
        }
    }
}
