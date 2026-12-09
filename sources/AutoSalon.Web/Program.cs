
using Application.Abstractions;
using Application.Requests;
using Infrastructure;
using Infrastructure.Requests;
using Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();

        // Add services to the container.

        builder.Services.AddControllersWithViews();
        builder.Services.AddRazorPages();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddScoped<IPurchaseRequestSubmissionService, PurchaseRequestSubmissionService>();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();
        var connectionString = builder.Configuration.GetConnectionString("AutoSalon")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__AutoSalon");
        builder.Services.AddDbContext<AutoSalonDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(builder.Configuration.GetConnectionString("AutoSalonLocal") ?? "Data Source=autosalon.db");
            }
        });
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/manager/login";
                options.AccessDeniedPath = "/manager/login";
                options.Cookie.Name = "AutoSalon.Manager";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                await db.Database.EnsureCreatedAsync();
            }
            if (app.Environment.IsDevelopment())
            {
                var year = DateTime.UtcNow.Year;
                var demoCars = new[]
                {
                    Vehicle.Create("WVWZZZ1JZXW000001", "Volkswagen", "Golf", year - 2, 24_000, 180_000_000, year),
                    Vehicle.Create("WVWZZZ1JZXW000002", "Volkswagen", "Passat", year - 1, 18_000, 230_000_000, year)
                };
                foreach (var car in demoCars)
                {
                    if (!await db.Vehicles.AnyAsync(vehicle => vehicle.Vin == car.Vin))
                    {
                        db.Vehicles.Add(car);
                    }
                }
                await db.SaveChangesAsync();
            }
        }

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Автосалон API"));
        }

        app.UseStaticFiles();
        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        app.UseAuthentication();
        app.UseAuthorization();


        app.MapControllers();
        app.MapRazorPages();
        app.MapControllerRoute(name: "default", pattern: "{controller=Catalog}/{action=Index}/{id?}");

        app.Run();
    }
}
