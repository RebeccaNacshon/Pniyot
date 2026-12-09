using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pniyot.Domain.Requests;

namespace Pniyot.Infrastructure.Persistence.Configurations;

internal sealed class RequestConfiguration : IEntityTypeConfiguration<Request>
{
    private static string RangeOf(string column, IEnumerable<int> values) =>
        $"[{column}] BETWEEN {values.Min()} AND {values.Max()}";

    public void Configure(EntityTypeBuilder<Request> builder)
    {
        builder.ToTable("Requests", t =>
        {
            // Built from the enums, so adding a value cannot leave the constraint behind.
            t.HasCheckConstraint("CK_Requests_Status", RangeOf("Status", Enum.GetValues<RequestStatus>().Select(v => (int)v)));
            t.HasCheckConstraint("CK_Requests_Priority", RangeOf("Priority", Enum.GetValues<RequestPriority>().Select(v => (int)v)));
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Title).HasMaxLength(Request.TitleMaxLength).IsRequired();
        builder.Property(r => r.OrganizationName).HasMaxLength(Request.OrganizationNameMaxLength).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(Request.DescriptionMaxLength);
        builder.Property(r => r.AssignedTo).HasMaxLength(Request.AssignedToMaxLength);
        builder.Property(r => r.Status).HasColumnType("tinyint");
        builder.Property(r => r.Priority).HasColumnType("tinyint");
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2(3)");
        builder.Property(r => r.UpdatedAt).HasColumnType("datetime2(3)");

        builder.Property(r => r.Version)
            .HasColumnName("RowVersion")
            .IsRowVersion()
            .HasConversion<byte[]>();

        builder.Ignore(r => r.DomainEvents);

        // Each index matches a filter or sort the list screen uses; see the README for the measurements.
        builder.HasIndex(r => new { r.Status, r.Priority, r.CreatedAt, r.Id })
            .IsDescending(false, false, true, true)
            .HasDatabaseName("IX_Requests_Status_Priority_CreatedAt");

        builder.HasIndex(r => new { r.AssignedTo, r.Status })
            .HasDatabaseName("IX_Requests_AssignedTo_Status");

        builder.HasIndex(r => r.OrganizationName)
            .HasDatabaseName("IX_Requests_OrganizationName");

        // Same order as the default sort (newest first), so page 1 reads 20 rows and stops.
        builder.HasIndex(r => new { r.CreatedAt, r.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_Requests_CreatedAt");

        // One per sortable column. SQL Server can read them backwards, so they cover Asc and Desc.
        builder.HasIndex(r => r.Priority).HasDatabaseName("IX_Requests_Priority");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_Requests_Status");
        builder.HasIndex(r => r.UpdatedAt).HasDatabaseName("IX_Requests_UpdatedAt");
        builder.HasIndex(r => r.Title).HasDatabaseName("IX_Requests_Title");
    }
}
