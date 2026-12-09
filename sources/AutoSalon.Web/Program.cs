
using Application.Abstractions;
using Application.Requests;
using Application.Sales;
using Infrastructure;
using Infrastructure.Requests;
using Infrastructure.Sales;
using Domain;
using AutoSalon.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web;

public partial class Program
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
        builder.Services.AddScoped<IPurchaseSaleCompletionService, PurchaseSaleCompletionService>();
        builder.Services.AddScoped<VehiclePhotoStorage>();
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
        builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = false;
            })
            .AddEntityFrameworkStores<AutoSalonDbContext>()
            .AddDefaultTokenProviders();
        builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/manager/login";
                options.AccessDeniedPath = "/manager/login";
                options.Cookie.Name = "AutoSalon.Identity";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.SlidingExpiration = false;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.Events.OnRedirectToLogin = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }
                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }
                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AutoSalonDbContext>();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                await db.Database.EnsureCreatedAsync();
                await SqliteIdentitySchema.EnsureCreatedAsync(db);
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

        await SeedManagerIdentityAsync(app.Services, app.Environment);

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

    private static async Task SeedManagerIdentityAsync(IServiceProvider services, IWebHostEnvironment environment)
    {
        if (!environment.IsDevelopment()) return;
        var configuration = services.GetRequiredService<IConfiguration>();
        var username = configuration["Manager:Username"];
        var password = configuration["Manager:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return;

        await using var scope = services.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        if (!await roles.RoleExistsAsync("Manager"))
        {
            var roleResult = await roles.CreateAsync(new IdentityRole("Manager"));
            if (!roleResult.Succeeded) throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }

        var user = await users.FindByNameAsync(username);
        if (user is null)
        {
            user = new IdentityUser { UserName = username, EmailConfirmed = true };
            var createResult = await users.CreateAsync(user, password);
            if (!createResult.Succeeded) throw new InvalidOperationException(string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }
        if (!await users.IsInRoleAsync(user, "Manager"))
        {
            var roleResult = await users.AddToRoleAsync(user, "Manager");
            if (!roleResult.Succeeded) throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }
    }
}
