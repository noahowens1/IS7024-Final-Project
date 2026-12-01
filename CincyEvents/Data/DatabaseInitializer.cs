using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace CincyEvents.Data;

public static class DatabaseInitializer
{
    private static readonly HashSet<(string Table, string Column)> AdditiveColumns =
    [
        ("AspNetUsers", "FirstName"),
        ("AspNetUsers", "LastName"),
        ("Events", "ExternalId"),
        ("Events", "Source")
    ];

    public static async Task InitializeAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await ValidateSchemaAsync(dbContext, allowAdditiveColumns: true, cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.AspNetUsers', 'FirstName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [FirstName] nvarchar(100) NULL;
            IF COL_LENGTH('dbo.AspNetUsers', 'LastName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [LastName] nvarchar(100) NULL;
            IF COL_LENGTH('dbo.Events', 'ExternalId') IS NULL
                ALTER TABLE [dbo].[Events] ADD [ExternalId] nvarchar(450) NULL;
            IF COL_LENGTH('dbo.Events', 'Source') IS NULL
                ALTER TABLE [dbo].[Events] ADD [Source] nvarchar(450) NULL;
            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Events_Source_ExternalId'
                    AND object_id = OBJECT_ID(N'[dbo].[Events]'))
                CREATE UNIQUE INDEX [IX_Events_Source_ExternalId]
                    ON [dbo].[Events] ([Source], [ExternalId])
                    WHERE [Source] IS NOT NULL AND [ExternalId] IS NOT NULL;
            """, cancellationToken);

        await ValidateSchemaAsync(dbContext, allowAdditiveColumns: false, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task ValidateSchemaAsync(
        ApplicationDbContext dbContext,
        bool allowAdditiveColumns,
        CancellationToken cancellationToken)
    {
        var requiredColumns = dbContext.Model.GetEntityTypes()
            .SelectMany(entityType =>
            {
                var tableName = entityType.GetTableName();
                if (tableName is null)
                {
                    return [];
                }

                var schema = entityType.GetSchema() ?? "dbo";
                var table = StoreObjectIdentifier.Table(tableName, entityType.GetSchema());
                return entityType.GetProperties()
                    .Select(property => new
                    {
                        Table = tableName,
                        Schema = schema,
                        Column = property.GetColumnName(table)
                    })
                    .Where(column => column.Column is not null)
                    .Select(column => (column.Table, column.Schema, Column: column.Column!));
            })
            .Distinct()
            .ToList();

        var existingColumnsByTable = new Dictionary<(string Schema, string Table), HashSet<string>>();
        foreach (var table in requiredColumns
                     .Select(column => (column.Schema, column.Table))
                     .Distinct())
        {
            var columns = await dbContext.Database.SqlQueryRaw<string>(
                    """
                    SELECT COLUMN_NAME AS [Value]
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = {0} AND TABLE_NAME = {1}
                    """,
                    table.Schema,
                    table.Table)
                .ToListAsync(cancellationToken);
            existingColumnsByTable[table] = columns.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var missingColumns = requiredColumns
            .Where(column =>
            {
                if (allowAdditiveColumns
                    && string.Equals(column.Schema, "dbo", StringComparison.OrdinalIgnoreCase)
                    && AdditiveColumns.Contains((column.Table, column.Column)))
                {
                    return false;
                }

                return !existingColumnsByTable[(column.Schema, column.Table)].Contains(column.Column);
            })
            .Select(column => $"{column.Schema}.{column.Table}.{column.Column}")
            .OrderBy(column => column, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (missingColumns.Length > 0)
        {
            throw new InvalidOperationException(
                "The connected database schema is incomplete. Missing required columns: "
                + string.Join(", ", missingColumns)
                + ". No existing data was deleted. Initialize a fresh database or apply the team's "
                + "approved schema upgrade before starting the application.");
        }
    }
}
