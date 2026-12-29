using System.Data;
using Microsoft.Data.SqlClient;

var options = GeneratorOptions.Parse(args);
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PerformDb")
    ?? throw new InvalidOperationException("Set ConnectionStrings__PerformDb before starting.");

Console.WriteLine("PERFORM synthetic data generator");
Console.WriteLine(options);
Console.WriteLine("All generated records are artificial and deterministic for the selected seed.");

await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();

if (!string.Equals(connection.Database, "PerformResearch", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Use an isolated PerformResearch database.");
await ResetAsync(connection);
var rng = new Random(options.Seed);

await InsertAccountsAsync(connection, options, rng);
await InsertTransactionsAsync(connection, options, rng);
await InsertTransactionAccountsAsync(connection, options);
await InsertResourcesAsync(connection, options, rng);
await InsertActivityEventsAsync(connection, options, rng);

Console.WriteLine("Synthetic dataset generation complete.");

static async Task ResetAsync(SqlConnection connection)
{
    const string sql = @"
DELETE FROM dbo.ActivityEvents;
DELETE FROM dbo.Resources;
DELETE FROM dbo.TransactionAccount;
DELETE FROM dbo.Transactions;
DELETE FROM dbo.Accounts;
IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id=OBJECT_ID('dbo.ActivityEvents') AND last_value IS NOT NULL)
    DBCC CHECKIDENT ('dbo.ActivityEvents', RESEED, 0);
IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id=OBJECT_ID('dbo.Resources') AND last_value IS NOT NULL)
    DBCC CHECKIDENT ('dbo.Resources', RESEED, 0);
IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id=OBJECT_ID('dbo.TransactionAccount') AND last_value IS NOT NULL)
    DBCC CHECKIDENT ('dbo.TransactionAccount', RESEED, 0);
IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id=OBJECT_ID('dbo.Transactions') AND last_value IS NOT NULL)
    DBCC CHECKIDENT ('dbo.Transactions', RESEED, 0);
IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id=OBJECT_ID('dbo.Accounts') AND last_value IS NOT NULL)
    DBCC CHECKIDENT ('dbo.Accounts', RESEED, 0);";
    await using var command = new SqlCommand(sql, connection) { CommandTimeout = 0 };
    await command.ExecuteNonQueryAsync();
}

static async Task InsertAccountsAsync(SqlConnection connection, GeneratorOptions o, Random rng)
{
    var categories = new[] { "Standard", "Growth", "Enterprise", "Research" };
    var regions = new[] { "North", "South", "East", "West", "Central" };
    for (int start = 1; start <= o.Accounts; start += o.BatchSize)
    {
        int count = Math.Min(o.BatchSize, o.Accounts - start + 1);
        var table = new DataTable();
        table.Columns.Add("AccountCode", typeof(string));
        table.Columns.Add("Category", typeof(string));
        table.Columns.Add("Region", typeof(string));
        table.Columns.Add("CreatedDate", typeof(DateTime));
        for (int i = 0; i < count; i++)
        {
            int n = start + i;
            table.Rows.Add($"ACC-{n:D8}", categories[rng.Next(categories.Length)], regions[rng.Next(regions.Length)], RandomDate(rng));
        }
        await BulkAsync(connection, "dbo.Accounts", table);
        Console.WriteLine($"Accounts: {Math.Min(start + count - 1, o.Accounts):N0}/{o.Accounts:N0}");
    }
}

static async Task InsertTransactionsAsync(SqlConnection connection, GeneratorOptions o, Random rng)
{
    var types = new[] { "Standard", "Batch", "Interactive", "Automated" };
    var statuses = new[] { "New", "Active", "Pending", "Completed", "Archived" };
    for (int start = 1; start <= o.Transactions; start += o.BatchSize)
    {
        int count = Math.Min(o.BatchSize, o.Transactions - start + 1);
        var table = new DataTable();
        table.Columns.Add("TransactionType", typeof(string));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("Amount", typeof(decimal));
        table.Columns.Add("CreatedDate", typeof(DateTime));
        table.Columns.Add("ModifiedDate", typeof(DateTime));
        table.Columns.Add("AuxiliaryPayload", typeof(string));
        for (int i = 0; i < count; i++)
        {
            var created = RandomDate(rng);
            table.Rows.Add(types[rng.Next(types.Length)], statuses[rng.Next(statuses.Length)], Math.Round((decimal)rng.NextDouble() * 100000m, 2), created, created.AddDays(rng.Next(0, 60)), Payload(rng));
        }
        await BulkAsync(connection, "dbo.Transactions", table);
        Console.WriteLine($"Transactions: {Math.Min(start + count - 1, o.Transactions):N0}/{o.Transactions:N0}");
    }
}

static async Task InsertTransactionAccountsAsync(SqlConnection connection, GeneratorOptions o)
{
    for (int start = 1; start <= o.Transactions; start += o.BatchSize)
    {
        int count = Math.Min(o.BatchSize, o.Transactions - start + 1);
        var table = new DataTable();
        table.Columns.Add("TransactionId", typeof(long));
        table.Columns.Add("AccountId", typeof(long));
        table.Columns.Add("RelationshipType", typeof(string));
        table.Columns.Add("CreatedDate", typeof(DateTime));
        for (int i = 0; i < count; i++)
        {
            long tx = start + i;
            long account = ((tx - 1) % o.Accounts) + 1;
            table.Rows.Add(tx, account, "Primary", new DateTime(2026, 1, 1).AddMinutes(tx % 500000));
        }
        await BulkAsync(connection, "dbo.TransactionAccount", table);
    }
}

static async Task InsertResourcesAsync(SqlConnection connection, GeneratorOptions o, Random rng)
{
    var types = new[] { "Metadata", "Configuration", "Attachment", "Reference" };
    long total = (long)o.Transactions * o.ResourcesPerTransaction;
    long emitted = 0;
    var table = ResourceTable();
    for (long tx = 1; tx <= o.Transactions; tx++)
    {
        for (int r = 1; r <= o.ResourcesPerTransaction; r++)
        {
            table.Rows.Add(tx, types[rng.Next(types.Length)], $"Resource-{tx}-{r}", $"Synthetic value {rng.Next(1, 1_000_000)}", RandomDate(rng), Payload(rng));
            emitted++;
            if (table.Rows.Count >= o.BatchSize)
            {
                await BulkAsync(connection, "dbo.Resources", table);
                table = ResourceTable();
                if (emitted % (o.BatchSize * 10L) == 0) Console.WriteLine($"Resources: {emitted:N0}/{total:N0}");
            }
        }
    }
    if (table.Rows.Count > 0) await BulkAsync(connection, "dbo.Resources", table);
    Console.WriteLine($"Resources: {emitted:N0}/{total:N0}");
}

static async Task InsertActivityEventsAsync(SqlConnection connection, GeneratorOptions o, Random rng)
{
    var types = new[] { "Created", "Updated", "Validated", "Processed", "Exported", "Reviewed" };
    var statuses = new[] { "Success", "Pending", "Skipped", "Retry" };
    long total = (long)o.Transactions * o.ActivitiesPerTransaction;
    long emitted = 0;
    var table = ActivityTable();
    for (long tx = 1; tx <= o.Transactions; tx++)
    {
        for (int a = 1; a <= o.ActivitiesPerTransaction; a++)
        {
            var created = RandomDate(rng);
            object processed = rng.NextDouble() < .85 ? created.AddMinutes(rng.Next(1, 1440)) : DBNull.Value;
            table.Rows.Add(tx, types[rng.Next(types.Length)], statuses[rng.Next(statuses.Length)], $"Synthetic event {tx}-{a}; payload marker {rng.Next(1, 1_000_000)}", created, processed, Payload(rng));
            emitted++;
            if (table.Rows.Count >= o.BatchSize)
            {
                await BulkAsync(connection, "dbo.ActivityEvents", table);
                table = ActivityTable();
                if (emitted % (o.BatchSize * 10L) == 0) Console.WriteLine($"Activity events: {emitted:N0}/{total:N0}");
            }
        }
    }
    if (table.Rows.Count > 0) await BulkAsync(connection, "dbo.ActivityEvents", table);
    Console.WriteLine($"Activity events: {emitted:N0}/{total:N0}");
}

static DataTable ResourceTable()
{
    var t = new DataTable();
    t.Columns.Add("TransactionId", typeof(long));
    t.Columns.Add("ResourceType", typeof(string));
    t.Columns.Add("ResourceName", typeof(string));
    t.Columns.Add("ResourceValue", typeof(string));
    t.Columns.Add("CreatedDate", typeof(DateTime));
    t.Columns.Add("AuxiliaryPayload", typeof(string));
    return t;
}

static DataTable ActivityTable()
{
    var t = new DataTable();
    t.Columns.Add("TransactionId", typeof(long));
    t.Columns.Add("EventType", typeof(string));
    t.Columns.Add("EventStatus", typeof(string));
    t.Columns.Add("EventDescription", typeof(string));
    t.Columns.Add("CreatedDate", typeof(DateTime));
    t.Columns.Add("ProcessedDate", typeof(DateTime));
    t.Columns.Add("AuxiliaryPayload", typeof(string));
    return t;
}

static string Payload(Random rng)
{
    var token = $"synthetic-{rng.Next(1, 1_000_000):D6}-";
    return string.Concat(Enumerable.Repeat(token, 12));
}

static DateTime RandomDate(Random rng)
{
    var start = new DateTime(2024, 1, 1);
    var end = new DateTime(2027, 1, 1);
    return start.AddSeconds(rng.NextInt64((long)(end - start).TotalSeconds));
}

static async Task BulkAsync(SqlConnection connection, string destination, DataTable table)
{
    using var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.TableLock, null)
    {
        DestinationTableName = destination,
        BatchSize = table.Rows.Count,
        BulkCopyTimeout = 0
    };
    foreach (DataColumn column in table.Columns)
        bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
    await bulk.WriteToServerAsync(table);
}

sealed record GeneratorOptions(int Accounts, int Transactions, int ResourcesPerTransaction, int ActivitiesPerTransaction, int BatchSize, int Seed)
{
    public static GeneratorOptions Parse(string[] args)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < args.Length - 1; i += 2) map[args[i]] = args[i + 1];
        int V(string key, int fallback) => map.TryGetValue(key, out var value) && int.TryParse(value, out var n) ? n : fallback;
        return new GeneratorOptions(
            V("--accounts", 20_000),
            V("--transactions", 100_000),
            V("--resources-per-transaction", 5),
            V("--activities-per-transaction", 10),
            V("--batch-size", 5_000),
            V("--seed", 42));
    }

    public override string ToString() => $"Accounts={Accounts:N0}, Transactions={Transactions:N0}, Resources/Transaction={ResourcesPerTransaction}, Activities/Transaction={ActivitiesPerTransaction}, BatchSize={BatchSize:N0}, Seed={Seed}";
}
