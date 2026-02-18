using DataExportLibrary.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace DataExportLibrary.Services;

/// <summary>
/// Extracts data from SQL Server stored procedures
/// </summary>
public sealed class DataExtractor
{
    private readonly string _connectionString;

    public DataExtractor(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>
    /// Extract data from multiple stored procedures
    /// </summary>
    public async Task<List<DataExtractionResult>> ExtractDataAsync(
        IEnumerable<SheetDefinition> sheets,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sheets);

        var sheetList = sheets.ToList();
        if (sheetList.Count == 0)
            throw new ArgumentException("At least one sheet definition is required.", nameof(sheets));

        var results = new List<DataExtractionResult>();

        foreach (var sheet in sheetList)
        {
            var result = await ExtractSingleAsync(sheet, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// Extract data from a single stored procedure
    /// </summary>
    private async Task<DataExtractionResult> ExtractSingleAsync(
        SheetDefinition sheet,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = sheet.StoredProcedureName;
            command.CommandTimeout = 300; // 5 minutes for large datasets

            // Add parameters if provided
            if (sheet.Parameters is not null)
            {
                foreach (var (key, value) in sheet.Parameters)
                {
                    command.Parameters.AddWithValue(key, value ?? DBNull.Value);
                }
            }

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            // Result Set 1: Headers/Metadata
            var headers = await ReadHeadersAsync(reader, cancellationToken);

            if (headers.Count == 0)
                throw new InvalidOperationException(
                    $"No headers returned from stored procedure '{sheet.StoredProcedureName}'");

            // Move to Result Set 2: Data rows
            if (!await reader.NextResultAsync(cancellationToken))
                throw new InvalidOperationException(
                    $"Expected second result set (data) from stored procedure '{sheet.StoredProcedureName}'");

            // Read data rows efficiently
            var dataRows = await ReadDataRowsAsync(reader, headers, cancellationToken);

            return new DataExtractionResult
            {
                Headers = headers,
                DataRows = dataRows,
                SheetName = sheet.SheetName
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to extract data from stored procedure '{sheet.StoredProcedureName}': {ex.Message}",
                ex);
        }
    }

    private static async Task<List<string>> ReadHeadersAsync(
        SqlDataReader reader,
        CancellationToken cancellationToken)
    {
        var headers = new List<string>();

        // Read first row which contains header names as values
        if (await reader.ReadAsync(cancellationToken))
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var headerValue = reader.IsDBNull(i)
                    ? $"Column{i + 1}"
                    : reader.GetString(i);
                headers.Add(headerValue);
            }
        }

        return headers;
    }

    private static async Task<List<IDictionary<string, object>>> ReadDataRowsAsync(
        SqlDataReader reader,
        List<string> headers,
        CancellationToken cancellationToken)
    {
        var dataRows = new List<IDictionary<string, object>>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < reader.FieldCount && i < headers.Count; i++)
            {
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                row[headers[i]] = value ?? string.Empty;
            }

            dataRows.Add(row);
        }

        return dataRows;
    }
}