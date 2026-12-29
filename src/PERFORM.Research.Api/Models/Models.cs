namespace PERFORM.Research.Api.Models;

public sealed record TransactionSummary(
    TransactionDto Transaction,
    AccountDto? Account,
    IReadOnlyList<ResourceDto> Resources,
    IReadOnlyList<ActivityEventDto> RecentActivity);

public sealed record TransactionDto(
    long TransactionId,
    string TransactionType,
    string Status,
    decimal Amount,
    DateTime CreatedDate,
    DateTime ModifiedDate);

public sealed record AccountDto(
    long AccountId,
    string AccountCode,
    string Category,
    string Region);

public sealed record ResourceDto(
    long ResourceId,
    string ResourceType,
    string ResourceName,
    string ResourceValue,
    DateTime CreatedDate);

public sealed record ActivityEventDto(
    long ActivityEventId,
    string EventType,
    string EventStatus,
    string EventDescription,
    DateTime CreatedDate,
    DateTime? ProcessedDate);

public sealed record ActivitySearchDto(
    long ActivityEventId,
    long TransactionId,
    string EventType,
    string EventStatus,
    DateTime CreatedDate);

public sealed record SummaryQueryResult(TransactionSummary? Summary, int DatabaseCalls);
public sealed record ActivityQueryResult(IReadOnlyList<ActivitySearchDto> Items, int DatabaseCalls);

public enum SummaryMode
{
    Baseline,
    Consolidated,
    Projected
}

public static class SummaryModeParser
{
    public static SummaryMode Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "baseline" => SummaryMode.Baseline,
        "consolidated" => SummaryMode.Consolidated,
        "projected" => SummaryMode.Projected,
        _ => throw new BadHttpRequestException("mode must be baseline, consolidated, or projected")
    };
}

public enum YearFilterMode
{
    NonSargable,
    Sargable
}

public static class YearFilterModeParser
{
    public static YearFilterMode Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "nonsargable" => YearFilterMode.NonSargable,
        "sargable" => YearFilterMode.Sargable,
        _ => throw new BadHttpRequestException("mode must be nonsargable or sargable")
    };
}
