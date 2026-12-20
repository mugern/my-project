using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Integration.Tests;

public sealed class VehicleSpecificationsWebTests
{
    [Test]
    public async Task CatalogFiltersAndManagerEditsUseStoredSpecifications()
    {
        using var factory = new SpecificationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            db.Vehicles.AddRange(
                new Vehicle("WVWZZZ1JZXW000001", "Alpha", "Hybrid", 2025, 0, 100, 2026,
                    new VehicleSpecifications(PowertrainType.Hybrid, DrivetrainType.Front, TransmissionType.Variator, 2487, 218)),
                new Vehicle("WVWZZZ1JZXW000002", "Beta", "Electric", 2024, 0, 200, 2026,
                    new VehicleSpecifications(PowertrainType.Electric, DrivetrainType.AllWheel, TransmissionType.SingleSpeed, null)),
                new Vehicle("WVWZZZ1JZXW000003", "Gamma", "Petrol", 2023, 0, 300, 2026,
                    new VehicleSpecifications(PowertrainType.Petrol, DrivetrainType.Rear, TransmissionType.Manual, 1998, 150)));
            await db.SaveChangesAsync();
        }

        using var filtered = JsonDocument.Parse(await client.GetStringAsync(
            "/api/vehicles?powertrain=Hybrid&drive=Front&transmission=Variator&displacementFrom=2000"));
        Assert.That(filtered.RootElement.GetArrayLength(), Is.EqualTo(1));
        Assert.That(filtered.RootElement[0].GetProperty("powertrain").GetString(), Is.EqualTo("Hybrid"));
        using var sorted = JsonDocument.Parse(await client.GetStringAsync("/api/vehicles?sort=volume-up"));
        Assert.That(sorted.RootElement.EnumerateArray().Select(v => v.GetProperty("brand").GetString()),
            Is.EqualTo(new[] { "Gamma", "Alpha", "Beta" }));
        using var byPower = JsonDocument.Parse(await client.GetStringAsync("/api/vehicles?sort=power-down"));
        Assert.That(byPower.RootElement.EnumerateArray().Select(v => v.GetProperty("brand").GetString()),
            Is.EqualTo(new[] { "Alpha", "Gamma", "Beta" }));
        using var powerFilter = JsonDocument.Parse(await client.GetStringAsync("/api/vehicles?horsepowerFrom=200&horsepowerTo=250"));
        Assert.That(powerFilter.RootElement.GetArrayLength(), Is.EqualTo(1));
        Assert.That(powerFilter.RootElement[0].GetProperty("horsepower").GetInt32(), Is.EqualTo(218));
        Assert.That((await client.GetAsync("/api/vehicles?horsepowerFrom=300&horsepowerTo=100")).StatusCode,
            Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await client.GetAsync("/api/vehicles?horsepowerFrom=0")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await client.GetAsync("/api/vehicles?displacementFrom=3000&displacementTo=1000")).StatusCode,
            Is.EqualTo(HttpStatusCode.BadRequest));
        var catalog = await client.GetStringAsync("/?Powertrain=Hybrid&Drive=Front");
        Assert.That(catalog, Does.Contain("Alpha"), WebUtility.HtmlDecode(Regex.Match(catalog, "<div class=\"notice\">.*?</div>").Value));
        Assert.That(catalog, Does.Not.Contain("Beta"));
        var detail = await client.GetStringAsync("/cars/1");
        Assert.That(detail, Does.Contain("2487"));
        Assert.That(WebUtility.HtmlDecode(detail), Does.Contain("218 л. с."));

        var login = await client.GetStringAsync("/manager/login");
        var token = Regex.Match(login, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "spec-manager", ["Password"] = "Specifications-Only-2026!", ["__RequestVerificationToken"] = token,
        });
        Assert.That((await client.PostAsync("/manager/login", form)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var create = await client.PostAsJsonAsync("/api/manager/vehicles", new
        {
            vin = "WVWZZZ1JZXW000004", brand = "Delta", model = "Test", year = 2024, mileage = 10,
            priceRub = 100000, description = "Комплектация с подогревом", powertrain = "Diesel", drive = "AllWheel", transmission = "Robot", engineDisplacementCc = 1995, horsepower = 160,
        });
        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt32();
        Assert.That(created.RootElement.GetProperty("description").GetString(), Is.EqualTo("Комплектация с подогревом"));
        Assert.That(created.RootElement.GetProperty("horsepower").GetInt32(), Is.EqualTo(160));
        var edit = await client.PutAsJsonAsync($"/api/manager/vehicles/{id}", new
        {
            brand = "Delta", model = "Test", year = 2024, mileage = 11,
            description = "Обновлённое описание", powertrain = "Electric", drive = "Rear", transmission = "SingleSpeed", engineDisplacementCc = (int?)null, horsepower = 220,
        });
        Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{id}")), Does.Contain("Обновлённое описание"));
        var editForm = await client.GetStringAsync($"/manager/vehicles/{id}/edit");
        Assert.That(editForm, Does.Contain("name=\"Powertrain\""));
        Assert.That(editForm, Does.Contain("name=\"Horsepower\""));
        Assert.That(editForm, Does.Contain("value=\"220\""));
        Assert.That(editForm, Does.Contain("selected=\"selected\" value=\"Electric\""));
        var invalid = await client.PutAsJsonAsync($"/api/manager/vehicles/{id}", new
        {
            brand = "Delta", model = "Test", year = 2024, mileage = 11,
            powertrain = "Electric", drive = "Rear", transmission = "SingleSpeed", engineDisplacementCc = 2000, horsepower = 220,
        });
        Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var missingPower = await client.PutAsJsonAsync($"/api/manager/vehicles/{id}", new
        {
            brand = "Delta", model = "Test", year = 2024, mileage = 11,
            powertrain = "Electric", drive = "Rear", transmission = "SingleSpeed", engineDisplacementCc = (int?)null,
        });
        Assert.That(missingPower.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private sealed class SpecificationFactory : WebApplicationFactory<AutoSalon.Web.Program>
    {
        private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"autosalon-specs-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Catalog:SeedDemo"] = "false", ["ConnectionStrings:AutoSalonLocal"] = $"Data Source={this.databasePath}",
                ["Manager:Username"] = "spec-manager", ["Manager:Password"] = "Specifications-Only-2026!",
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
}
