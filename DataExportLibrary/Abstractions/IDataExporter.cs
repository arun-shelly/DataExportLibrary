using DataExportLibrary.Models;

namespace DataExportLibrary.Abstractions;

/// <summary>
/// Contract for data exporters
/// </summary>
public interface IDataExporter
{
    /// <summary>
    /// Export data to the target format
    /// </summary>
    Task<string> ExportAsync(
        IEnumerable<DataExtractionResult> dataResults,
        ExportOptions options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the file extension for this exporter (e.g., ".xlsx", ".csv")
    /// </summary>
    string FileExtension { get; }
}