using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Pniyot.Domain.Requests;
using Pniyot.Domain.Users;

namespace Pniyot.Application.Common;

public interface IPniyotDbContext
{
    DbSet<Request> Requests { get; }
    DbSet<RequestStatusChange> RequestStatusChanges { get; }
    DbSet<User> Users { get; }

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
