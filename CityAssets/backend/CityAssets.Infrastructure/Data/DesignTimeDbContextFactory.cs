using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CityAssets.Infrastructure.Data;

/// <summary>
/// Used only by "dotnet ef migrations add". It lets anyone create a migration without a
/// database or secrets. The real connection string is read from user secrets at runtime.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=cityassets_design")
            .Options;

        return new AppDbContext(options);
    }
}
