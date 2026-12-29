using System.Data;
using Microsoft.Data.SqlClient;
using PERFORM.Research.Api.Models;

namespace PERFORM.Research.Api.Data;

public sealed class SyntheticRepository
{
    private readonly SqlConnectionFactory _factory;

    public SyntheticRepository(SqlConnectionFactory factory) => _factory = factory;

    public async Task<SummaryQueryResult> GetSummaryBaselineAsync(long transactionId, CancellationToken ct)
    {
        await using var connection = await _factory.OpenAsync(ct);
        var calls = 0;

        // E1 baseline: deliberately fragmented, round-trip-heavy access.
        var transaction = await ReadTransactionAsync(connection, transactionId, ct); calls++;
        if (transaction is null) return new SummaryQueryResult(null, calls);

        var accountId = await ReadAccountIdAsync(connection, transactionId, ct); calls++;
        AccountDto? account = null;
        if (accountId is not null)
        {
            account = await ReadAccountAsync(connection, accountId.Value, ct); calls++;
        }

        var resourceIds = await ReadIdsAsync(connection,
            "SELECT ResourceId FROM dbo.Resources WHERE TransactionId = @TransactionId ORDER BY ResourceId;",
            "ResourceId", transactionId, ct); calls++;

        var resources = new List<ResourceDto>(resourceIds.Count);
        foreach (var id in resourceIds)
        {
            var resource = await ReadResourceWideAsync(connection, id, ct); calls++;
            if (resource is not null) resources.Add(resource);
        }

        var activityIds = await ReadIdsAsync(connection,
            "SELECT TOP (20) ActivityEventId FROM dbo.ActivityEvents WHERE TransactionId = @TransactionId ORDER BY CreatedDate DESC;",
            "ActivityEventId", transactionId, ct); calls++;

        var activity = new List<ActivityEventDto>(activityIds.Count);
        foreach (var id in activityIds)
        {
            var item = await ReadActivityWideAsync(connection, id, ct); calls++;
            if (item is not null) activity.Add(item);
        }

        return new SummaryQueryResult(new TransactionSummary(transaction, account, resources, activity), calls);
    }

    public async Task<SummaryQueryResult> GetSummaryConsolidatedAsync(long transactionId, CancellationToken ct)
    {
        await using var connection = await _factory.OpenAsync(ct);
        var calls = 0;

        var transaction = await ReadTransactionAsync(connection, transactionId, ct); calls++;
        if (transaction is null) return new SummaryQueryResult(null, calls);

        AccountDto? account = null;
        await using (var command = CreateCommand(connection, @"
SELECT TOP (1) a.*
FROM dbo.TransactionAccount ta
JOIN dbo.Accounts a ON a.AccountId = ta.AccountId
WHERE ta.TransactionId = @TransactionId
ORDER BY ta.TransactionAccountId;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            if (await reader.ReadAsync(ct))
            {
                account = new AccountDto(
                    reader.GetInt64(reader.GetOrdinal("AccountId")),
                    reader.GetString(reader.GetOrdinal("AccountCode")),
                    reader.GetString(reader.GetOrdinal("Category")),
                    reader.GetString(reader.GetOrdinal("Region")));
            }
        }

        var resources = new List<ResourceDto>();
        await using (var command = CreateCommand(connection, "SELECT * FROM dbo.Resources WHERE TransactionId = @TransactionId ORDER BY ResourceId;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            while (await reader.ReadAsync(ct)) resources.Add(MapResource(reader));
        }

        var activity = new List<ActivityEventDto>();
        await using (var command = CreateCommand(connection, "SELECT TOP (20) * FROM dbo.ActivityEvents WHERE TransactionId = @TransactionId ORDER BY CreatedDate DESC;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            while (await reader.ReadAsync(ct)) activity.Add(MapActivity(reader));
        }

        return new SummaryQueryResult(new TransactionSummary(transaction, account, resources, activity), calls);
    }

    public async Task<SummaryQueryResult> GetSummaryProjectedAsync(long transactionId, CancellationToken ct)
    {
        await using var connection = await _factory.OpenAsync(ct);
        var calls = 0;

        TransactionDto? transaction = null;
        await using (var command = CreateCommand(connection, @"
SELECT TransactionId, TransactionType, Status, Amount, CreatedDate, ModifiedDate
FROM dbo.Transactions
WHERE TransactionId = @TransactionId;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            if (await reader.ReadAsync(ct)) transaction = MapTransaction(reader);
        }
        if (transaction is null) return new SummaryQueryResult(null, calls);

        AccountDto? account = null;
        await using (var command = CreateCommand(connection, @"
SELECT TOP (1) a.AccountId, a.AccountCode, a.Category, a.Region
FROM dbo.TransactionAccount ta
JOIN dbo.Accounts a ON a.AccountId = ta.AccountId
WHERE ta.TransactionId = @TransactionId
ORDER BY ta.TransactionAccountId;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            if (await reader.ReadAsync(ct))
            {
                account = new AccountDto(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
            }
        }

        var resources = new List<ResourceDto>();
        await using (var command = CreateCommand(connection, @"
SELECT ResourceId, ResourceType, ResourceName, ResourceValue, CreatedDate
FROM dbo.Resources
WHERE TransactionId = @TransactionId
ORDER BY ResourceId;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            while (await reader.ReadAsync(ct))
            {
                resources.Add(new ResourceDto(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDateTime(4)));
            }
        }

        var activity = new List<ActivityEventDto>();
        await using (var command = CreateCommand(connection, @"
SELECT TOP (20) ActivityEventId, EventType, EventStatus, EventDescription, CreatedDate, ProcessedDate
FROM dbo.ActivityEvents
WHERE TransactionId = @TransactionId
ORDER BY CreatedDate DESC;", transactionId))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            calls++;
            while (await reader.ReadAsync(ct))
            {
                activity.Add(new ActivityEventDto(
                    reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDateTime(4),
                    reader.IsDBNull(5) ? null : reader.GetDateTime(5)));
            }
        }

        return new SummaryQueryResult(new TransactionSummary(transaction, account, resources, activity), calls);
    }

    public async Task<ActivityQueryResult> GetActivityByYearNonSargableAsync(int year, int limit, CancellationToken ct)
    {
        await using var connection = await _factory.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT TOP (@Limit) ActivityEventId, TransactionId, EventType, EventStatus, CreatedDate
FROM dbo.ActivityEvents
WHERE YEAR(CreatedDate) = @Year
ORDER BY CreatedDate DESC;";
        command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
        command.Parameters.Add(new SqlParameter("@Year", SqlDbType.Int) { Value = year });
        return new ActivityQueryResult(await ReadActivitySearchAsync(command, ct), 1);
    }

    public async Task<ActivityQueryResult> GetActivityByYearSargableAsync(int year, int limit, CancellationToken ct)
    {
        await using var connection = await _factory.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT TOP (@Limit) ActivityEventId, TransactionId, EventType, EventStatus, CreatedDate
FROM dbo.ActivityEvents
WHERE CreatedDate >= @StartDate AND CreatedDate < @EndDate
ORDER BY CreatedDate DESC;";
        command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
        command.Parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime2) { Value = new DateTime(year, 1, 1) });
        command.Parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime2) { Value = new DateTime(year + 1, 1, 1) });
        return new ActivityQueryResult(await ReadActivitySearchAsync(command, ct), 1);
    }

    private static async Task<List<ActivitySearchDto>> ReadActivitySearchAsync(SqlCommand command, CancellationToken ct)
    {
        var items = new List<ActivitySearchDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            items.Add(new ActivitySearchDto(reader.GetInt64(0), reader.GetInt64(1), reader.GetString(2), reader.GetString(3), reader.GetDateTime(4)));
        }
        return items;
    }

    private static SqlCommand CreateCommand(SqlConnection connection, string sql, long transactionId)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new SqlParameter("@TransactionId", SqlDbType.BigInt) { Value = transactionId });
        return command;
    }

    private static async Task<TransactionDto?> ReadTransactionAsync(SqlConnection connection, long transactionId, CancellationToken ct)
    {
        await using var command = CreateCommand(connection, "SELECT * FROM dbo.Transactions WHERE TransactionId = @TransactionId;", transactionId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapTransaction(reader) : null;
    }

    private static async Task<long?> ReadAccountIdAsync(SqlConnection connection, long transactionId, CancellationToken ct)
    {
        await using var command = CreateCommand(connection,
            "SELECT TOP (1) AccountId FROM dbo.TransactionAccount WHERE TransactionId = @TransactionId ORDER BY TransactionAccountId;",
            transactionId);
        var value = await command.ExecuteScalarAsync(ct);
        return value is null or DBNull ? null : Convert.ToInt64(value);
    }

    private static async Task<AccountDto?> ReadAccountAsync(SqlConnection connection, long accountId, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM dbo.Accounts WHERE AccountId = @AccountId;";
        command.Parameters.Add(new SqlParameter("@AccountId", SqlDbType.BigInt) { Value = accountId });
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new AccountDto(
            reader.GetInt64(reader.GetOrdinal("AccountId")),
            reader.GetString(reader.GetOrdinal("AccountCode")),
            reader.GetString(reader.GetOrdinal("Category")),
            reader.GetString(reader.GetOrdinal("Region")));
    }

    private static async Task<List<long>> ReadIdsAsync(SqlConnection connection, string sql, string idColumn, long transactionId, CancellationToken ct)
    {
        await using var command = CreateCommand(connection, sql, transactionId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var ord = reader.GetOrdinal(idColumn);
        var ids = new List<long>();
        while (await reader.ReadAsync(ct)) ids.Add(reader.GetInt64(ord));
        return ids;
    }

    private static async Task<ResourceDto?> ReadResourceWideAsync(SqlConnection connection, long resourceId, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM dbo.Resources WHERE ResourceId = @ResourceId;";
        command.Parameters.Add(new SqlParameter("@ResourceId", SqlDbType.BigInt) { Value = resourceId });
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapResource(reader) : null;
    }

    private static async Task<ActivityEventDto?> ReadActivityWideAsync(SqlConnection connection, long activityEventId, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM dbo.ActivityEvents WHERE ActivityEventId = @ActivityEventId;";
        command.Parameters.Add(new SqlParameter("@ActivityEventId", SqlDbType.BigInt) { Value = activityEventId });
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapActivity(reader) : null;
    }

    private static TransactionDto MapTransaction(SqlDataReader reader) => new(
        reader.GetInt64(reader.GetOrdinal("TransactionId")),
        reader.GetString(reader.GetOrdinal("TransactionType")),
        reader.GetString(reader.GetOrdinal("Status")),
        reader.GetDecimal(reader.GetOrdinal("Amount")),
        reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
        reader.GetDateTime(reader.GetOrdinal("ModifiedDate")));

    private static ResourceDto MapResource(SqlDataReader reader) => new(
        reader.GetInt64(reader.GetOrdinal("ResourceId")),
        reader.GetString(reader.GetOrdinal("ResourceType")),
        reader.GetString(reader.GetOrdinal("ResourceName")),
        reader.GetString(reader.GetOrdinal("ResourceValue")),
        reader.GetDateTime(reader.GetOrdinal("CreatedDate")));

    private static ActivityEventDto MapActivity(SqlDataReader reader) => new(
        reader.GetInt64(reader.GetOrdinal("ActivityEventId")),
        reader.GetString(reader.GetOrdinal("EventType")),
        reader.GetString(reader.GetOrdinal("EventStatus")),
        reader.GetString(reader.GetOrdinal("EventDescription")),
        reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
        reader.IsDBNull(reader.GetOrdinal("ProcessedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("ProcessedDate")));
}
