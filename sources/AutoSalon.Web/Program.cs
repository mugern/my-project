
using Application.Abstractions;
using Infrastructure;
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
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IClock, SystemClock>();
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
            if (!await db.Vehicles.AnyAsync())
            {
                var year = DateTime.UtcNow.Year;
                db.Vehicles.AddRange(
                    Vehicle.Create("WVWZZZ1JZXW000001", "Volkswagen", "Golf", year - 2, 24_000, 2_190_000_00, year),
                    Vehicle.Create("WBA8E9G50GNU00002", "BMW", "3 серии", year - 3, 38_500, 3_490_000_00, year),
                    Vehicle.Create("XW8ZZZ61ZHG000003", "Toyota", "Camry", year - 1, 12_800, 4_150_000_00, year),
                    Vehicle.Create("Z94CB41AAGR000004", "Kia", "Rio", year - 4, 56_000, 1_590_000_00, year),
                    Vehicle.Create("SALWA2BN8HA000005", "Land Rover", "Range Rover Evoque", year - 2, 31_000, 5_890_000_00, year));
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
        app.MapControllerRoute(name: "default", pattern: "{controller=Catalog}/{action=Index}/{id?}");

        app.Run();
    }
}
