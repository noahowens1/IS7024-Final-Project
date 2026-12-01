using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CincyEvents.Data;

public static class DatabaseInitializer
{
    private static readonly string[] RequiredEventColumns =
    [
        "Id",
        "Name",
        "Description",
        "StartsAt"
    ];

    private static readonly string[] AddedUserColumns =
    [
        "FirstName",
        "LastName"
    ];

    private static readonly string[] SavedEventColumns =
    [
        "Id",
        "UserId",
        "EventId",
        "SavedAtUtc"
    ];

    private static readonly string[] AddedEventColumns =
    [
        "Source",
        "ExternalId",
        "Category",
        "EndAtUtc",
        "TimeZoneId",
        "Venue",
        "PriceMin",
        "PriceMax",
        "TicketUrl",
        "IsSample"
    ];

    public static async Task InitializeAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        var provider = dbContext.Database.ProviderName;
        if (string.Equals(provider, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
        {
            return;
        }

        if (!string.Equals(provider, "Microsoft.EntityFrameworkCore.SqlServer", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Database initialization does not support provider '{provider}'.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await ValidateSchemaAsync(dbContext, allowAdditiveColumns: true, cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            IF COL_LENGTH(N'dbo.AspNetUsers', N'FirstName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [FirstName] nvarchar(100) NULL;
            IF COL_LENGTH(N'dbo.AspNetUsers', N'LastName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [LastName] nvarchar(100) NULL;
            IF COL_LENGTH(N'dbo.Events', N'Source') IS NULL
                ALTER TABLE [dbo].[Events] ADD [Source] nvarchar(450) NULL;
            IF COL_LENGTH(N'dbo.Events', N'ExternalId') IS NULL
                ALTER TABLE [dbo].[Events] ADD [ExternalId] nvarchar(450) NULL;
            IF COL_LENGTH(N'dbo.Events', N'Category') IS NULL
                ALTER TABLE [dbo].[Events] ADD [Category] nvarchar(100) NULL;
            IF COL_LENGTH(N'dbo.Events', N'EndAtUtc') IS NULL
                ALTER TABLE [dbo].[Events] ADD [EndAtUtc] datetime2 NULL;
            IF COL_LENGTH(N'dbo.Events', N'TimeZoneId') IS NULL
                ALTER TABLE [dbo].[Events] ADD [TimeZoneId] nvarchar(100) NULL;
            IF COL_LENGTH(N'dbo.Events', N'Venue') IS NULL
                ALTER TABLE [dbo].[Events] ADD [Venue] nvarchar(200) NULL;
            IF COL_LENGTH(N'dbo.Events', N'PriceMin') IS NULL
                ALTER TABLE [dbo].[Events] ADD [PriceMin] decimal(18, 2) NULL;
            IF COL_LENGTH(N'dbo.Events', N'PriceMax') IS NULL
                ALTER TABLE [dbo].[Events] ADD [PriceMax] decimal(18, 2) NULL;
            IF COL_LENGTH(N'dbo.Events', N'TicketUrl') IS NULL
                ALTER TABLE [dbo].[Events] ADD [TicketUrl] nvarchar(2048) NULL;
            IF COL_LENGTH(N'dbo.Events', N'IsSample') IS NULL
                ALTER TABLE [dbo].[Events] ADD [IsSample] bit NOT NULL
                    CONSTRAINT [DF_Events_IsSample] DEFAULT ((0)) WITH VALUES;
            """,
            cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE object_id = OBJECT_ID(N'[dbo].[Events]')
                    AND name = N'IX_Events_Source_ExternalId')
                CREATE UNIQUE INDEX [IX_Events_Source_ExternalId]
                    ON [dbo].[Events] ([Source], [ExternalId])
                    WHERE [Source] IS NOT NULL AND [ExternalId] IS NOT NULL;
            """,
            cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'[dbo].[Events]')
                    AND name = N'CK_Events_EndAtUtc_AfterStartAtUtc')
                ALTER TABLE [dbo].[Events] WITH CHECK ADD CONSTRAINT
                    [CK_Events_EndAtUtc_AfterStartAtUtc]
                    CHECK ([EndAtUtc] IS NULL OR [EndAtUtc] >= [StartsAt]);
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'[dbo].[Events]')
                    AND name = N'CK_Events_Prices_NonNegative')
                ALTER TABLE [dbo].[Events] WITH CHECK ADD CONSTRAINT
                    [CK_Events_Prices_NonNegative]
                    CHECK (([PriceMin] IS NULL OR [PriceMin] >= 0)
                        AND ([PriceMax] IS NULL OR [PriceMax] >= 0));
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'[dbo].[Events]')
                    AND name = N'CK_Events_PriceMax_AfterPriceMin')
                ALTER TABLE [dbo].[Events] WITH CHECK ADD CONSTRAINT
                    [CK_Events_PriceMax_AfterPriceMin]
                    CHECK ([PriceMin] IS NULL OR [PriceMax] IS NULL
                        OR [PriceMax] >= [PriceMin]);

            IF OBJECT_ID(N'[dbo].[SavedEvents]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[SavedEvents] (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [UserId] nvarchar(450) NOT NULL,
                    [EventId] int NOT NULL,
                    [SavedAtUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_SavedEvents] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_SavedEvents_AspNetUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
                        ON DELETE CASCADE,
                    CONSTRAINT [FK_SavedEvents_Events_EventId]
                        FOREIGN KEY ([EventId]) REFERENCES [dbo].[Events] ([Id])
                        ON DELETE NO ACTION
                );
            END;

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE object_id = OBJECT_ID(N'[dbo].[SavedEvents]')
                    AND name = N'IX_SavedEvents_UserId_EventId')
                CREATE UNIQUE INDEX [IX_SavedEvents_UserId_EventId]
                    ON [dbo].[SavedEvents] ([UserId], [EventId]);
            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE object_id = OBJECT_ID(N'[dbo].[SavedEvents]')
                    AND name = N'IX_SavedEvents_EventId')
                CREATE INDEX [IX_SavedEvents_EventId]
                    ON [dbo].[SavedEvents] ([EventId]);
            IF NOT EXISTS (
                SELECT 1 FROM sys.foreign_keys
                WHERE parent_object_id = OBJECT_ID(N'[dbo].[SavedEvents]')
                    AND name = N'FK_SavedEvents_AspNetUsers_UserId')
                ALTER TABLE [dbo].[SavedEvents] WITH CHECK ADD CONSTRAINT
                    [FK_SavedEvents_AspNetUsers_UserId]
                    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
                    ON DELETE CASCADE;
            IF NOT EXISTS (
                SELECT 1 FROM sys.foreign_keys
                WHERE parent_object_id = OBJECT_ID(N'[dbo].[SavedEvents]')
                    AND name = N'FK_SavedEvents_Events_EventId')
                ALTER TABLE [dbo].[SavedEvents] WITH CHECK ADD CONSTRAINT
                    [FK_SavedEvents_Events_EventId]
                    FOREIGN KEY ([EventId]) REFERENCES [dbo].[Events] ([Id])
                    ON DELETE NO ACTION;
            """,
            cancellationToken);

        await ValidateSchemaAsync(dbContext, allowAdditiveColumns: false, cancellationToken);
        await ValidateModelSchemaAsync(dbContext, cancellationToken);
        await ValidateEventUniqueIndexAsync(dbContext, cancellationToken);
        await ValidateSavedEventUniqueIndexAsync(dbContext, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task ValidateModelSchemaAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var expectedColumnsByTable = dbContext.Model.GetEntityTypes()
            .Where(entityType => entityType.GetTableName() is not null)
            .GroupBy(
                entityType => (
                    Schema: entityType.GetSchema()
                        ?? dbContext.Model.GetDefaultSchema()
                        ?? "dbo",
                    Table: entityType.GetTableName()!),
                StringTupleComparer.Instance)
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(entityType =>
                {
                    var storeObject = StoreObjectIdentifier.Table(
                        group.Key.Table,
                        group.Key.Schema);
                    return entityType.GetProperties()
                        .Select(property => property.GetColumnName(storeObject))
                        .Where(column => column is not null)
                        .Select(column => column!);
                })
                    .ToHashSet(StringComparer.OrdinalIgnoreCase),
                StringTupleComparer.Instance);

        var missingColumns = new List<string>();
        foreach (var (table, expectedColumns) in expectedColumnsByTable)
        {
            var actualColumns = await GetColumnsAsync(
                dbContext,
                table.Table,
                table.Schema,
                cancellationToken);
            missingColumns.AddRange(
                expectedColumns
                    .Where(column => !actualColumns.Contains(column))
                    .Select(column => $"{table.Schema}.{table.Table}.{column}"));
        }

        if (missingColumns.Count > 0)
        {
            throw new InvalidOperationException(
                "The connected SQL Server schema is incomplete. Missing required columns: "
                + string.Join(", ", missingColumns.OrderBy(column => column, StringComparer.OrdinalIgnoreCase))
                + ". No existing data was deleted. Restore the required application schema before retrying.");
        }
    }

    private static async Task ValidateSchemaAsync(
        ApplicationDbContext dbContext,
        bool allowAdditiveColumns,
        CancellationToken cancellationToken)
    {
        var userColumns = await GetColumnsAsync(dbContext, "AspNetUsers", "dbo", cancellationToken);
        var eventColumns = await GetColumnsAsync(dbContext, "Events", "dbo", cancellationToken);
        var savedEventColumns = await GetColumnsAsync(dbContext, "SavedEvents", "dbo", cancellationToken);
        var missingColumns = new List<string>();
        var requiredUserColumns = new List<string> { "Id" };

        if (!allowAdditiveColumns)
        {
            requiredUserColumns.AddRange(AddedUserColumns);
        }

        AddMissingColumns(missingColumns, "AspNetUsers", requiredUserColumns, userColumns);
        AddMissingColumns(
            missingColumns,
            "Events",
            RequiredEventColumns,
            eventColumns,
            allowAdditiveColumns ? AddedEventColumns : []);

        if (savedEventColumns.Count > 0)
        {
            AddMissingColumns(missingColumns, "SavedEvents", SavedEventColumns, savedEventColumns);
        }
        else if (!allowAdditiveColumns)
        {
            missingColumns.AddRange(SavedEventColumns.Select(column => $"dbo.SavedEvents.{column}"));
        }

        if (missingColumns.Count > 0)
        {
            throw new InvalidOperationException(
                "The connected SQL Server schema is incomplete. Missing required columns: "
                + string.Join(", ", missingColumns.OrderBy(column => column, StringComparer.OrdinalIgnoreCase))
                + ". No existing data was deleted. Restore the required application schema before retrying.");
        }
    }

    private static async Task<HashSet<string>> GetColumnsAsync(
        ApplicationDbContext dbContext,
        string tableName,
        string schema,
        CancellationToken cancellationToken)
    {
        var columns = await dbContext.Database.SqlQueryRaw<string>(
                """
                SELECT COLUMN_NAME AS [Value]
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = {0} AND TABLE_NAME = {1}
                """,
                schema,
                tableName)
            .ToListAsync(cancellationToken);
        return columns.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static void AddMissingColumns(
        List<string> missingColumns,
        string tableName,
        IEnumerable<string> requiredColumns,
        HashSet<string> existingColumns,
        IEnumerable<string>? allowedMissingColumns = null)
    {
        var allowed = (allowedMissingColumns ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        missingColumns.AddRange(
            requiredColumns
                .Where(column => !existingColumns.Contains(column) && !allowed.Contains(column))
                .Select(column => $"dbo.{tableName}.{column}"));
    }

    private static async Task ValidateSavedEventUniqueIndexAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var isUnique = await dbContext.Database.SqlQueryRaw<int>(
                """
                SELECT CASE WHEN EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE object_id = OBJECT_ID(N'[dbo].[SavedEvents]')
                        AND name = N'IX_SavedEvents_UserId_EventId'
                        AND is_unique = 1
                        AND (
                            SELECT COUNT(*)
                            FROM sys.index_columns AS indexed_columns
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.is_included_column = 0
                        ) = 2
                        AND EXISTS (
                            SELECT 1
                            FROM sys.index_columns AS indexed_columns
                            INNER JOIN sys.columns AS indexed_column
                                ON indexed_column.object_id = indexed_columns.object_id
                                AND indexed_column.column_id = indexed_columns.column_id
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.key_ordinal = 1
                                AND indexed_column.name = N'UserId'
                        )
                        AND EXISTS (
                            SELECT 1
                            FROM sys.index_columns AS indexed_columns
                            INNER JOIN sys.columns AS indexed_column
                                ON indexed_column.object_id = indexed_columns.object_id
                                AND indexed_column.column_id = indexed_columns.column_id
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.key_ordinal = 2
                                AND indexed_column.name = N'EventId'
                        )
                ) THEN 1 ELSE 0 END AS [Value]
                """)
            .SingleAsync(cancellationToken);

        if (isUnique != 1)
        {
            throw new InvalidOperationException(
                "The SavedEvents user/event uniqueness constraint could not be verified.");
        }
    }

    private static async Task ValidateEventUniqueIndexAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var isUnique = await dbContext.Database.SqlQueryRaw<int>(
                """
                SELECT CASE WHEN EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE object_id = OBJECT_ID(N'[dbo].[Events]')
                        AND name = N'IX_Events_Source_ExternalId'
                        AND is_unique = 1
                        AND filter_definition LIKE N'%Source%IS NOT NULL%'
                        AND filter_definition LIKE N'%ExternalId%IS NOT NULL%'
                        AND (
                            SELECT COUNT(*)
                            FROM sys.index_columns AS indexed_columns
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.is_included_column = 0
                        ) = 2
                        AND EXISTS (
                            SELECT 1
                            FROM sys.index_columns AS indexed_columns
                            INNER JOIN sys.columns AS indexed_column
                                ON indexed_column.object_id = indexed_columns.object_id
                                AND indexed_column.column_id = indexed_columns.column_id
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.key_ordinal = 1
                                AND indexed_column.name = N'Source'
                        )
                        AND EXISTS (
                            SELECT 1
                            FROM sys.index_columns AS indexed_columns
                            INNER JOIN sys.columns AS indexed_column
                                ON indexed_column.object_id = indexed_columns.object_id
                                AND indexed_column.column_id = indexed_columns.column_id
                            WHERE indexed_columns.object_id = sys.indexes.object_id
                                AND indexed_columns.index_id = sys.indexes.index_id
                                AND indexed_columns.key_ordinal = 2
                                AND indexed_column.name = N'ExternalId'
                        )
                ) THEN 1 ELSE 0 END AS [Value]
                """)
            .SingleAsync(cancellationToken);

        if (isUnique != 1)
        {
            throw new InvalidOperationException(
                "The Events source/external ID uniqueness constraint could not be verified.");
        }
    }

    private sealed class StringTupleComparer : IEqualityComparer<(string Schema, string Table)>
    {
        public static StringTupleComparer Instance { get; } = new();

        public bool Equals((string Schema, string Table) x, (string Schema, string Table) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Schema, y.Schema)
            && StringComparer.OrdinalIgnoreCase.Equals(x.Table, y.Table);

        public int GetHashCode((string Schema, string Table) value) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(value.Schema),
                StringComparer.OrdinalIgnoreCase.GetHashCode(value.Table));
    }
}
