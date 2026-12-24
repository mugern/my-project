using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure;

/// <summary>Создаёт контекст для команд EF Core во время проектирования.</summary>
public sealed class AutoSalonDbContextFactory : IDesignTimeDbContextFactory<AutoSalonDbContext>
{
    /// <inheritdoc />
    public AutoSalonDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AutoSalonDbContext>()
            .UseNpgsql("Host=localhost;Database=autosalon;Username=postgres")
            .Options;
        return new AutoSalonDbContext(options);
    }
}
