using CsvHelper;
using CsvHelper.Configuration;
using DataExportLibrary.Abstractions;
using DataExportLibrary.Models;
using System.Globalization;
using System.Text;

namespace DataExportLibrary.Exporters;

/// <summary>
/// Exports data to CSV format using CsvHelper
/// </summary>
public sealed class CsvExporter : IDataExporter
{
    public string FileExtension => ".csv";

    public async Task<string> ExportAsync(
        IEnumerable<DataExtractionResult> dataResults,
        ExportOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataResults);
        ArgumentNullException.ThrowIfNull(options);

        var resultsList = dataResults.ToList();
        if (resultsList.Count == 0)
            throw new ArgumentException("At least one data result is required.", nameof(dataResults));

        // Ensure output folder exists
        Directory.CreateDirectory(options.OutputFolder);

        var timestamp = options.IncludeTimestamp
            ? $"_{DateTime.Now:yyyyMMdd_HHmmss}"
            : string.Empty;

        // For CSV: if multiple sheets, create separate files with sheet name suffix
        var exportedFiles = new List<string>();

        if (resultsList.Count == 1)
        {
            // Single file
            var fileName = $"{options.FileNamePrefix}{timestamp}{FileExtension}";
            var filePath = Path.Combine(options.OutputFolder, fileName);
            await WriteCsvFileAsync(resultsList[0], filePath, cancellationToken);
            return filePath;
        }
        else
        {
            // Multiple files (one per sheet)
            foreach (var result in resultsList)
            {
                var sanitizedSheetName = SanitizeFileName(result.SheetName);
                var fileName = $"{options.FileNamePrefix}_{sanitizedSheetName}{timestamp}{FileExtension}";
                var filePath = Path.Combine(options.OutputFolder, fileName);
                await WriteCsvFileAsync(result, filePath, cancellationToken);
                exportedFiles.Add(filePath);
            }

            // Return first file path (or could return comma-separated list)
            return exportedFiles[0];
        }
    }

    private static async Task WriteCsvFileAsync(
        DataExtractionResult result,
        string filePath,
        CancellationToken cancellationToken)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Encoding = Encoding.UTF8,
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim
        };

        await using var writer = new StreamWriter(filePath, false, Encoding.UTF8);
        await using var csv = new CsvWriter(writer, config);

        // Write headers
        foreach (var header in result.Headers)
        {
            csv.WriteField(header);
        }
        await csv.NextRecordAsync();

        // Write data rows
        foreach (var row in result.DataRows)
        {
            foreach (var header in result.Headers)
            {
                if (row.TryGetValue(header, out var value))
                {
                    csv.WriteField(FormatValue(value));
                }
                else
                {
                    csv.WriteField(string.Empty);
                }
            }
            await csv.NextRecordAsync();
        }

        await csv.FlushAsync();
    }

    private static string FormatValue(object? value)
    {
        if (value is null or DBNull)
            return string.Empty;

        return value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss"),
            DateOnly d => d.ToString("yyyy-MM-dd"),
            TimeOnly t => t.ToString("HH:mm:ss"),
            decimal or double or float => Convert.ToDouble(value).ToString(CultureInfo.InvariantCulture),
            bool b => b.ToString(),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static string SanitizeFileName(string name)
    {
        // Remove invalid file name characters
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = string.Concat(name.Where(c => !invalid.Contains(c)));
        return sanitized.Replace(" ", "_");
    }
}