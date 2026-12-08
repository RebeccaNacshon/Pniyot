using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pniyot.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PniyotDbContext>
{
    public PniyotDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Pniyot")
            ?? "Server=localhost,1433;Database=Pniyot;User Id=sa;Password=Dev_Passw0rd!;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<PniyotDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new PniyotDbContext(options);
    }
}
