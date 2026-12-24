using System.Net;
using Domain;
using Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Integration.Tests;

[TestFixture, Category("SQLite HTTP")]
public sealed class WebsiteAcceptanceTests
{
    private AcceptanceFactory factory = null!;
    private HttpClient client = null!;

    [SetUp]
    public void StartWebsite()
    {
        this.factory = new AcceptanceFactory();
        this.client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var scope = this.factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
        db.Vehicles.AddRange(
            new Vehicle("WVWZZZ1JZXW000001", "Volkswagen", "Golf", 2024, 24000, 180_000_000, 2026),
            new Vehicle("WBA8E9G50GNU00002", "BMW", "3 серии", 2023, 38500, 230_000_000, 2026));
        db.SaveChanges();
    }

    [TearDown]
    public void StopWebsite()
    {
        this.client.Dispose();
        this.factory.Dispose();
    }

    [Test]
    public async Task BrowserAndApiFlow_CompletesSaleAndKeepsInventoryConsistent()
    {
        var catalogPage = await this.client.GetAsync("/");
        Assert.That(catalogPage.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var catalog = await this.client.GetFromJsonAsync<List<VehicleResponse>>("/api/vehicles");
        Assert.That(catalog, Has.Count.EqualTo(2));

        var anonymousManagerApi = await this.client.GetAsync("/api/manager/requests");
        Assert.That(anonymousManagerApi.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var firstRequest = await this.SubmitRequest(1, "Покупатель подтверждённый", "+79990000101");
        var waitingRequest = await this.SubmitRequest(1, "Покупатель ожидающий", "+79990000102");
        var unconfirmedRequest = await this.SubmitRequest(2, "Покупатель без брони", "+79990000103");

        await this.SignInAsManager();
        var confirm = await this.client.PostAsync($"/api/manager/requests/{firstRequest.RequestId}/confirm", null);
        Assert.That(confirm.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var saleResponse = await this.client.PostAsync($"/api/manager/requests/{firstRequest.RequestId}/sell", null);
        Assert.That(saleResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        Assert.That(sale, Is.Not.Null);
        Assert.That(sale!.ClosedRequestCount, Is.EqualTo(1));

        var repeatedSale = await this.client.PostAsync($"/api/manager/requests/{firstRequest.RequestId}/sell", null);
        var unconfirmedSale = await this.client.PostAsync($"/api/manager/requests/{unconfirmedRequest.RequestId}/sell", null);
        Assert.That(repeatedSale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(unconfirmedSale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

        var journalPage = await this.client.GetAsync("/manager/sales");
        var sales = await this.client.GetFromJsonAsync<List<SaleRowResponse>>("/api/manager/sales");
        var requests = await this.client.GetFromJsonAsync<List<ManagerRequestResponse>>("/api/manager/requests");
        var soldVehicle = await this.client.GetFromJsonAsync<VehicleResponse>("/api/manager/vehicles/1");
        var untouchedVehicle = await this.client.GetFromJsonAsync<VehicleResponse>("/api/manager/vehicles/2");
        var publicInventory = await this.client.GetFromJsonAsync<List<VehicleResponse>>("/api/vehicles");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(journalPage.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(sales, Has.Count.EqualTo(1));
            Assert.That(sales![0].AmountKopecks, Is.EqualTo(180_000_000));
            Assert.That(requests!.Single(item => item.Id == waitingRequest.RequestId).Status, Is.EqualTo("Cancelled"));
            Assert.That(soldVehicle!.Status, Is.EqualTo("Sold"));
            Assert.That(untouchedVehicle!.Status, Is.EqualTo("Available"));
            Assert.That(publicInventory!.Select(item => item.Id), Does.Not.Contain(1));
        }
    }

    private async Task<RequestResponse> SubmitRequest(int vehicleId, string name, string phone)
    {
        var response = await this.client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/requests", new { customerName = name, customerPhone = phone });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await response.Content.ReadFromJsonAsync<RequestResponse>())!;
    }

    [Test]
    public async Task ChiefManagesStaff_AndTotalsIncludeFormerManagers()
    {
        using var seller = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.That((await seller.GetAsync("/admin/")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        await this.SignInAsManager();
        const string password = "Example-Employee-2026!";
        const string create = "/admin/new";
        Assert.That((await this.client.PostAsync(create, null)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        await SendForm(create, create, new() { ["Login"] = "seller", ["Password"] = password, ["Confirmation"] = password });
        var dashboard = await this.client.GetStringAsync("/admin/");
        var editUrl = Regex.Match(dashboard, @"/admin/[\w-]+/edit").Value;
        Assert.That(editUrl, Is.Not.Empty);
        await SignInAsManager(seller, "seller", password);
        Assert.That((await seller.GetAsync("/admin/")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await seller.PostAsync(create, null)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var first = await this.SubmitRequest(1, "Первый клиент", "+79990000101");
        var second = await this.SubmitRequest(2, "Второй клиент", "+79990000102");
        await Sell(this.client, first.RequestId);
        await Sell(seller, second.RequestId);

        await SendForm(editUrl, editUrl, new() { ["Login"] = "renamed" });
        Assert.That((await seller.GetAsync("/manager")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        await SignInAsManager(seller, "renamed", password);
        await SendForm("/admin/", editUrl.Replace("/edit", "/delete"), new());
        Assert.That((await seller.GetAsync("/manager")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await this.client.GetAsync(editUrl)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var html = WebUtility.HtmlDecode(await this.client.GetStringAsync("/admin/")).Replace('\u00a0', ' ');
        Assert.That(html, Does.Contain("4 100 000,00").And.Contain("2 050 000,00").And.Contain("Архив"));
        using var scope = this.factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<Application.Management.ITeamService>();
        var report = await service.ReportAsync(default);
        var chief = report.Staff.Single(row => row.IsChief);
        var former = report.Staff.Single(row => row.Archived);
        Assert.That(chief.Sales.Revenue, Is.EqualTo(1_800_000m));
        Assert.That(former.Login, Is.EqualTo("renamed"));
        Assert.That(former.Sales.Revenue, Is.EqualTo(2_300_000m));
        Assert.That(report.Total.Count, Is.EqualTo(2));
        Assert.That(await service.RemoveAsync(chief.Id, default), Is.Not.Null);

        static async Task Sell(HttpClient http, int id)
        {
            Assert.That((await http.PostAsync($"/api/manager/requests/{id}/confirm", null)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await http.PostAsync($"/api/manager/requests/{id}/sell", null)).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        }

        async Task SendForm(string page, string path, Dictionary<string, string> fields)
        {
            var formPage = await this.client.GetStringAsync(page);
            fields["__RequestVerificationToken"] = Regex.Match(formPage, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            using var form = new FormUrlEncodedContent(fields);
            var result = await this.client.PostAsync(path, form);
            Assert.That(result.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), path);
        }
    }

    private async Task SignInAsManager(HttpClient? http = null, string username = "acceptance-manager", string password = "Acceptance-Only-2026!")
    {
        http ??= this.client;
        var page = await http.GetStringAsync("/manager/login");
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.That(match.Success, Is.True, "Login form must provide an anti-forgery token.");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = password,
            ["__RequestVerificationToken"] = match.Groups[1].Value
        });
        var response = await http.PostAsync("/manager/login", form);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    private sealed class AcceptanceFactory : WebApplicationFactory<AutoSalon.Web.Program>
    {
        private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"autosalon-acceptance-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Catalog:SeedDemo"] = "false",
                ["ConnectionStrings:AutoSalonLocal"] = $"Data Source={this.databasePath}",
                ["Manager:Username"] = "acceptance-manager",
                ["Manager:Password"] = "Acceptance-Only-2026!"
            }));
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

    private sealed record VehicleResponse(int Id, string Status);
    private sealed record RequestResponse(int RequestId);
    private sealed record SaleResponse(int SaleId, long AmountKopecks, int ClosedRequestCount);
    private sealed record SaleRowResponse(int Id, long AmountKopecks);
    private sealed record ManagerRequestResponse(int Id, int VehicleId, string Status);
}
