using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence;

/// <summary>
/// Lets `dotnet ef` build the context without the web host, so it never needs the real configuration.
/// The connection string is a placeholder: migrations are generated offline.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=linkup_design_time;Username=design;Password=design",
                o => o.UseNetTopologySuite())
            .Options;
        return new ApplicationDbContext(options);
    }
}
