using ClosedXML.Excel;
using DataExportLibrary.Abstractions;
using DataExportLibrary.Models;

namespace DataExportLibrary.Exporters;

/// <summary>
/// Exports data to Excel format using ClosedXML
/// </summary>
public sealed class ExcelExporter : IDataExporter
{
    public string FileExtension => ".xlsx";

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

        // Generate filename
        var timestamp = options.IncludeTimestamp
            ? $"_{DateTime.Now:yyyyMMdd_HHmmss}"
            : string.Empty;
        var fileName = $"{options.FileNamePrefix}{timestamp}{FileExtension}";
        var filePath = Path.Combine(options.OutputFolder, fileName);

        using var workbook = new XLWorkbook();

        foreach (var result in resultsList)
        {
            AddWorksheet(workbook, result, options);
        }

        // Save async (wrap in Task.Run since ClosedXML doesn't have true async save)
        await Task.Run(() => workbook.SaveAs(filePath), cancellationToken);

        return filePath;
    }

    private static void AddWorksheet(
        XLWorkbook workbook,
        DataExtractionResult result,
        ExportOptions options)
    {
        var worksheet = workbook.Worksheets.Add(SanitizeSheetName(result.SheetName));
        
        // Add headers in first row
        for (int i = 0; i < result.Headers.Count; i++)
        {
            worksheet.Cell(1, i + 1).Value = result.Headers[i];
        }

        // Style header row
        var headerRange = worksheet.Range(1, 1, 1, result.Headers.Count);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

        // Add data rows
        if (result.DataRows.Count > 0)
        {
            int rowIndex = 2;
            foreach (var dataRow in result.DataRows)
            {
                for (int colIndex = 0; colIndex < result.Headers.Count; colIndex++)
                {
                    var header = result.Headers[colIndex];
                    if (dataRow.TryGetValue(header, out var value))
                    {
                        var cell = worksheet.Cell(rowIndex, colIndex + 1);
                        SetCellValue(cell, value);
                    }
                }
                rowIndex++;
            }

            // Style data range
            var dataRange = worksheet.Range(2, 1, rowIndex - 1, result.Headers.Count);
            dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Hair;
        }

        // Apply options
        if (options.AutoFitColumns)
        {
            worksheet.Columns().AdjustToContents();
        }

        if (options.FreezeHeaderRow)
        {
            worksheet.SheetView.FreezeRows(1);
        }

        // Create table for better Excel experience
        if (result.DataRows.Count > 0)
        {
            var tableRange = worksheet.Range(1, 1, result.DataRows.Count + 1, result.Headers.Count);
            var table = tableRange.CreateTable();
            table.Theme = XLTableTheme.TableStyleLight9;
        }
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        if (value is null or DBNull)
        {
            cell.Value = string.Empty;
            return;
        }

        switch (value)
        {
            case DateTime dt:
                cell.Value = dt;
                cell.Style.DateFormat.Format = "yyyy-MM-dd HH:mm:ss";
                break;
            case DateOnly d:
                cell.Value = d.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "yyyy-MM-dd";
                break;
            case TimeOnly t:
                cell.Value = t.ToTimeSpan();
                cell.Style.DateFormat.Format = "HH:mm:ss";
                break;
            case decimal or double or float:
                cell.Value = Convert.ToDouble(value);
                break;
            case int or long or short or byte:
                cell.Value = Convert.ToInt64(value);
                break;
            case bool b:
                cell.Value = b;
                break;
            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    private static string SanitizeSheetName(string name)
    {
        // Excel worksheet names: max 31 chars, no [ ] : * ? / \
        var invalid = new[] { '[', ']', ':', '*', '?', '/', '\\' };
        var sanitized = string.Concat(name.Where(c => !invalid.Contains(c)));
        return sanitized.Length > 31 ? sanitized[..31] : sanitized;
    }
}