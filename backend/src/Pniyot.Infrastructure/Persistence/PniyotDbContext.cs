using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Common;
using Pniyot.Domain.Requests;
using Pniyot.Domain.Users;

namespace Pniyot.Infrastructure.Persistence;

public sealed class PniyotDbContext(DbContextOptions<PniyotDbContext> options)
    : DbContext(options), IPniyotDbContext
{
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<RequestStatusChange> RequestStatusChanges => Set<RequestStatusChange>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PniyotDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
}
