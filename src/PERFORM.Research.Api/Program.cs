using Microsoft.Data.SqlClient;
using PERFORM.Research.Api.Data;
using PERFORM.Research.Api.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PerformDb")
    ?? throw new InvalidOperationException("ConnectionStrings:PerformDb is required.");

builder.Services.AddSingleton(new SqlConnectionFactory(connectionString));
builder.Services.AddScoped<SyntheticRepository>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));

app.MapGet("/api/v1/transactions/{transactionId:long}/summary",
    async (long transactionId, string? mode, SyntheticRepository repository, HttpResponse response, CancellationToken cancellationToken) =>
    {
        var selectedMode = SummaryModeParser.Parse(mode);
        var result = selectedMode switch
        {
            SummaryMode.Baseline => await repository.GetSummaryBaselineAsync(transactionId, cancellationToken),
            SummaryMode.Consolidated => await repository.GetSummaryConsolidatedAsync(transactionId, cancellationToken),
            SummaryMode.Projected => await repository.GetSummaryProjectedAsync(transactionId, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

        response.Headers["X-Db-Calls"] = result.DatabaseCalls.ToString();
        response.Headers["X-Perform-Mode"] = selectedMode.ToString();

        return result.Summary is null
            ? Results.NotFound(new { transactionId })
            : Results.Ok(result.Summary);
    });

app.MapGet("/api/v1/activity/by-year/{year:int}",
    async (int year, string? mode, int? limit, SyntheticRepository repository, HttpResponse response, CancellationToken cancellationToken) =>
    {
        if (year < 2000 || year > 2100)
            return Results.BadRequest(new { error = "Year must be between 2000 and 2100." });

        var rowLimit = Math.Clamp(limit ?? 200, 1, 2000);
        var selectedMode = YearFilterModeParser.Parse(mode);

        var result = selectedMode switch
        {
            YearFilterMode.NonSargable => await repository.GetActivityByYearNonSargableAsync(year, rowLimit, cancellationToken),
            YearFilterMode.Sargable => await repository.GetActivityByYearSargableAsync(year, rowLimit, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

        response.Headers["X-Db-Calls"] = result.DatabaseCalls.ToString();
        response.Headers["X-Perform-Mode"] = selectedMode.ToString();
        return Results.Ok(result.Items);
    });

app.Run();
