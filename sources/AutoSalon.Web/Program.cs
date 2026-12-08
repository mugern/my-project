
using Application.Abstractions;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AutoSalon.Web;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.

        builder.Services.AddControllers();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IClock, SystemClock>();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();
        var connectionString = builder.Configuration.GetConnectionString("AutoSalon")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__AutoSalon");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            builder.Services.AddDbContext<AutoSalonDbContext>(options => options.UseNpgsql(connectionString));
        }

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Автосалон API"));
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();


        app.MapControllers();

        app.Run();
    }
}
