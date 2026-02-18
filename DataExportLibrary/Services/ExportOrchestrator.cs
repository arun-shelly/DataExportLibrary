using DataExportLibrary.Factories;
using DataExportLibrary.Models;

namespace DataExportLibrary.Services;

/// <summary>
/// Orchestrates the complete export process: extraction + export
/// </summary>
public sealed class ExportOrchestrator
{
    private readonly DataExtractor _dataExtractor;

    public ExportOrchestrator(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _dataExtractor = new DataExtractor(connectionString);
    }

    /// <summary>
    /// Extract data from stored procedures and export to the specified format
    /// </summary>
    public async Task<string> ExecuteExportAsync(
        IEnumerable<SheetDefinition> sheets,
        ExportOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sheets);
        ArgumentNullException.ThrowIfNull(options);

        // Step 1: Extract data from SQL Server
        var dataResults = await _dataExtractor.ExtractDataAsync(sheets, cancellationToken);

        // Step 2: Create appropriate exporter using factory
        var exporter = DataExporterFactory.CreateExporter(options.Format);

        // Step 3: Export to target format
        var filePath = await exporter.ExportAsync(dataResults, options, cancellationToken);

        return filePath;
    }
}