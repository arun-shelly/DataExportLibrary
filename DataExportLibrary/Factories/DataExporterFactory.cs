using DataExportLibrary.Abstractions;
using DataExportLibrary.Exporters;
using DataExportLibrary.Models;

namespace DataExportLibrary.Factories;

/// <summary>
/// Factory for creating data exporters based on export format
/// </summary>
public static class DataExporterFactory
{
    /// <summary>
    /// Create an exporter instance based on the specified format
    /// </summary>
    public static IDataExporter CreateExporter(ExportFormat format)
    {
        return format switch
        {
            ExportFormat.Excel => new ExcelExporter(),
            ExportFormat.Csv => new CsvExporter(),
            _ => throw new NotSupportedException($"Export format '{format}' is not supported.")
        };
    }

    /// <summary>
    /// Get all available export formats
    /// </summary>
    public static IEnumerable<ExportFormat> GetAvailableFormats()
    {
        return Enum.GetValues<ExportFormat>();
    }
}