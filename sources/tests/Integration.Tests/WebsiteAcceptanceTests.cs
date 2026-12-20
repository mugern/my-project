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

    [OneTimeSetUp]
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

    [OneTimeTearDown]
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

    private async Task SignInAsManager()
    {
        var page = await this.client.GetStringAsync("/manager/login");
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.That(match.Success, Is.True, "Login form must provide an anti-forgery token.");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "acceptance-manager",
            ["Password"] = "Acceptance-Only-2026!",
            ["__RequestVerificationToken"] = match.Groups[1].Value
        });
        var response = await this.client.PostAsync("/manager/login", form);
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
