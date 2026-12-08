using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pniyot.Application.Auth;
using Pniyot.Domain.Users;
using Pniyot.Infrastructure.Persistence;

namespace Pniyot.Seeder;

public sealed partial class DatabaseSeeder(PniyotDbContext db, IPasswordHasher passwords, ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(SeedOptions options, CancellationToken ct)
    {
        await MigrateWhenDatabaseIsReadyAsync(ct);
        await SeedUsersAsync(ct);

        var existing = await db.Requests.CountAsync(ct);
        if (existing > 0 && !options.Reset)
        {
            LogSkipped(existing);
            return;
        }

        await db.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET RECOVERY SIMPLE;", ct);

        var stopwatch = Stopwatch.StartNew();
        var (requests, changes) = new TestDataGenerator(options.RandomSeed, options.AnchorUtc).Generate(options.Count);
        LogGenerated(requests.Count, changes.Count, stopwatch.ElapsedMilliseconds);

        var connectionString = db.Database.GetConnectionString()!;
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

        await ExecuteAsync(connection, transaction, """
            DELETE FROM RequestStatusChanges;
            DELETE FROM Requests;
            DBCC CHECKIDENT ('RequestStatusChanges', RESEED, 0);
            """, ct);

        stopwatch.Restart();
        await BulkCopyAsync(connection, transaction, "Requests", ToRequestsTable(requests), keepIdentity: true, ct);
        await BulkCopyAsync(connection, transaction, "RequestStatusChanges", ToChangesTable(changes), keepIdentity: false, ct);
        await transaction.CommitAsync(ct);

        await ExecuteAsync(connection, null, "UPDATE STATISTICS Requests; UPDATE STATISTICS RequestStatusChanges;", ct);

        LogLoaded(stopwatch.ElapsedMilliseconds, options.RandomSeed, options.AnchorUtc);
    }

    private async Task SeedUsersAsync(CancellationToken ct)
    {
        var existing = await db.Users.Select(u => u.UserName).ToListAsync(ct);
        var missing = TestDataGenerator.DemoUsers.Where(u => !existing.Contains(u.UserName)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        foreach (var user in missing)
        {
            db.Users.Add(User.Create(user.UserName, user.DisplayName, passwords.Hash(TestDataGenerator.DemoPassword)));
        }

        await db.SaveChangesAsync(ct);
        LogUsersCreated(missing.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created {Count} demo users")]
    private partial void LogUsersCreated(int count);

    private async Task MigrateWhenDatabaseIsReadyAsync(CancellationToken ct)
    {
        const int maxAttempts = 12;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(ct);
                return;
            }
            catch (SqlException ex) when (ex.Number == DatabaseAlreadyExists && attempt < maxAttempts)
            {
                LogDatabaseRecovering(attempt);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    private const int DatabaseAlreadyExists = 1801;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database is still recovering (attempt {Attempt}); retrying in 5 seconds")]
    private partial void LogDatabaseRecovering(int attempt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database already has {Count} requests; skipping. Use --reset to recreate.")]
    private partial void LogSkipped(int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Generated {Requests} requests and {Changes} status changes in {Ms} ms")]
    private partial void LogGenerated(int requests, int changes, long ms);

    [LoggerMessage(Level = LogLevel.Information, Message = "Bulk-loaded data in {Ms} ms (seed {Seed}, anchor {Anchor:yyyy-MM-dd})")]
    private partial void LogLoaded(long ms, int seed, DateTime anchor);

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction? transaction, string sql, CancellationToken ct)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task BulkCopyAsync(
        SqlConnection connection, SqlTransaction transaction, string table, DataTable data, bool keepIdentity, CancellationToken ct)
    {
        var copyOptions = SqlBulkCopyOptions.TableLock | (keepIdentity ? SqlBulkCopyOptions.KeepIdentity : SqlBulkCopyOptions.Default);
        using var bulk = new SqlBulkCopy(connection, copyOptions, transaction)
        {
            DestinationTableName = table,
            BatchSize = 10_000,
            BulkCopyTimeout = 300,
        };

        foreach (DataColumn column in data.Columns)
        {
            bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }

        await bulk.WriteToServerAsync(data, ct);
    }

    private static DataTable ToRequestsTable(IReadOnlyList<SeedRequest> rows)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Title", typeof(string));
        table.Columns.Add("OrganizationName", typeof(string));
        table.Columns.Add("Description", typeof(string));
        table.Columns.Add("Status", typeof(byte));
        table.Columns.Add("Priority", typeof(byte));
        table.Columns.Add("AssignedTo", typeof(string));
        table.Columns.Add("CreatedAt", typeof(DateTime));
        table.Columns.Add("UpdatedAt", typeof(DateTime));

        foreach (var r in rows)
        {
            table.Rows.Add(r.Id, r.Title, r.OrganizationName, r.Description, (byte)r.Status, (byte)r.Priority,
                (object?)r.AssignedTo ?? DBNull.Value, r.CreatedAt, r.UpdatedAt);
        }

        return table;
    }

    private static DataTable ToChangesTable(IReadOnlyList<SeedStatusChange> rows)
    {
        var table = new DataTable();
        table.Columns.Add("RequestId", typeof(int));
        table.Columns.Add("PreviousStatus", typeof(byte));
        table.Columns.Add("NewStatus", typeof(byte));
        table.Columns.Add("ChangedAt", typeof(DateTime));
        table.Columns.Add("ChangedBy", typeof(string));

        foreach (var c in rows)
        {
            table.Rows.Add(c.RequestId, (byte)c.PreviousStatus, (byte)c.NewStatus, c.ChangedAt, c.ChangedBy);
        }

        return table;
    }
}
