using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pniyot.Domain.Requests;

namespace Pniyot.Infrastructure.Persistence.Configurations;

internal sealed class RequestStatusChangeConfiguration : IEntityTypeConfiguration<RequestStatusChange>
{
    public void Configure(EntityTypeBuilder<RequestStatusChange> builder)
    {
        builder.ToTable("RequestStatusChanges");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.PreviousStatus).HasColumnType("tinyint");
        builder.Property(c => c.NewStatus).HasColumnType("tinyint");
        builder.Property(c => c.ChangedAt).HasColumnType("datetime2(3)");
        builder.Property(c => c.ChangedBy).HasMaxLength(RequestStatusChange.ChangedByMaxLength).IsRequired();

        builder.HasOne<Request>()
            .WithMany()
            .HasForeignKey(c => c.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.RequestId, c.ChangedAt })
            .HasDatabaseName("IX_RequestStatusChanges_RequestId_ChangedAt");
    }
}
