
using Microsoft.AspNetCore.HttpOverrides;
using Application.Abstractions;
using Application.Management;
using Application.Persistence;
using Application.Requests;
using Application.Sales;
using Infrastructure;
using Infrastructure.Requests;
using Infrastructure.Repositories;
using Infrastructure.Sales;
using Domain;
using AutoSalon.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace AutoSalon.Web;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();

        builder.Services.AddControllersWithViews().AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddRazorPages();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddScoped<IPurchaseRequestSubmissionService, PurchaseRequestSubmissionService>();
        builder.Services.AddScoped<IPurchaseSaleCompletionService, PurchaseSaleCompletionService>();
        builder.Services.AddScoped<IPurchaseRequestTransitionService, PurchaseRequestTransitionService>();
        builder.Services.AddScoped<ITeamService, TeamService>();
        builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
        builder.Services.AddScoped<IPurchaseRequestRepository, PurchaseRequestRepository>();
        builder.Services.AddScoped<ISaleRepository, SaleRepository>();
        builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
        builder.Services.AddScoped<IReviewPhotoRepository, ReviewPhotoRepository>();
        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
        builder.Services.AddScoped<VehiclePhotoStorage>();
        builder.Services.AddSingleton<ReviewDevice>();
        builder.Services.AddScoped<ReviewReader>();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("review-writes", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 60, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true,
                }));
            options.AddPolicy("review-creation", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10, Window = TimeSpan.FromHours(1), QueueLimit = 0, AutoReplenishment = true,
                }));
        });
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
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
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
                    if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/admin"))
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
                await SqliteVehicleSpecificationsSchema.EnsureCreatedAsync(db);
                await SqliteReviewSchema.EnsureCreatedAsync(db);
            }
            if (app.Configuration.GetValue("Catalog:SeedDemo", app.Environment.IsDevelopment()))
            {
                if (!await db.Vehicles.AnyAsync())
                {
                    db.Vehicles.AddRange(DemoCatalog.CreateVehicles());
                    await db.SaveChangesAsync();
                }
                await DemoCatalog.FillMissingSpecificationsAsync(db);
            }
        }

        await SeedManagerIdentityAsync(app.Services, app.Environment);

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Автосалон API"));
        }

        if (app.Configuration["Hosting:ProxyAddress"] is { Length: > 0 } proxy)
        {
            var headers = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor };
            headers.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
            app.UseForwardedHeaders(headers);
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseStaticFiles();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapRazorPages();
        app.MapControllerRoute(name: "default", pattern: "{controller=Catalog}/{action=Index}/{id?}");

        app.Run();
    }

    private static async Task SeedManagerIdentityAsync(IServiceProvider services, IWebHostEnvironment environment)
    {

        var configuration = services.GetRequiredService<IConfiguration>();
        if (!environment.IsDevelopment() && !configuration.GetValue<bool>("Manager:Bootstrap")) return;
        var username = configuration["Manager:Username"];
        var password = configuration["Manager:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            if (environment.IsDevelopment()) return;
            throw new InvalidOperationException("Задайте Manager:Username и Manager:Password для первого входа.");
        }

        await using var scope = services.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        if (!await roles.RoleExistsAsync("Manager"))
        {
            var roleResult = await roles.CreateAsync(new IdentityRole("Manager"));
            if (!roleResult.Succeeded) throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }

        var user = await users.FindByNameAsync(username);
        if (user is not null && !await users.IsInRoleAsync(user, "Manager"))
            throw new InvalidOperationException("Основной логин занят учётной записью без прав менеджера.");
        if (user is null)
        {
            user = new IdentityUser { UserName = username, EmailConfirmed = true };
            var createResult = await users.CreateAsync(user, password);
            if (!createResult.Succeeded) throw new InvalidOperationException(string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }
        if (!await roles.RoleExistsAsync("ChiefManager"))
        {
            var created = await roles.CreateAsync(new IdentityRole("ChiefManager"));
            if (!created.Succeeded) throw new InvalidOperationException("Не удалось создать роль главного менеджера.");
        }
        if (!await users.IsInRoleAsync(user, "Manager"))
        {
            var roleResult = await users.AddToRoleAsync(user, "Manager");
            if (!roleResult.Succeeded) throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }
        var chiefs = await users.GetUsersInRoleAsync("ChiefManager");
        if (chiefs.Count == 0)
        {
            var assigned = await users.AddToRoleAsync(user, "ChiefManager");
            if (!assigned.Succeeded) throw new InvalidOperationException("Не удалось назначить главного менеджера.");
        }
    }
}
