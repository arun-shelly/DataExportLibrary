namespace DataExportLibrary.Models;

/// <summary>
/// Export format types
/// </summary>
public enum ExportFormat
{
    Excel,
    Csv
}

/// <summary>
/// Configuration for export operation
/// </summary>
public record ExportOptions
{
    public required string OutputFolder { get; init; }
    public required string FileNamePrefix { get; init; }
    public required ExportFormat Format { get; init; }
    public bool IncludeTimestamp { get; init; } = true;
    public bool AutoFitColumns { get; init; } = true;
    public bool FreezeHeaderRow { get; init; } = true;
}

/// <summary>
/// Definition for a single sheet/file (one stored procedure)
/// </summary>
public record SheetDefinition
{
    public required string StoredProcedureName { get; init; }
    public required string SheetName { get; init; }
    public Dictionary<string, object>? Parameters { get; init; }
}

/// <summary>
/// Result of data extraction from stored procedure
/// </summary>
public sealed record DataExtractionResult
{
    public required List<string> Headers { get; init; }
    public required List<IDictionary<string, object>> DataRows { get; init; }
    public required string SheetName { get; init; }
}