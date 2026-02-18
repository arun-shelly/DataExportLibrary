using DataExportLibrary.Factories;
using DataExportLibrary.Models;
using DataExportLibrary.Services;
using Microsoft.Extensions.Configuration;

// Load configuration
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

var connectionString = configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found");

var outputFolder = configuration["ExportSettings:OutputFolder"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SqlExports");

var fileNamePrefix = configuration["ExportSettings:FileNamePrefix"] ?? "DataExport";

Console.WriteLine("=== SQL Stored Procedure Export Demo (Factory Pattern) ===");
Console.WriteLine($"Connection: {MaskConnectionString(connectionString)}");
Console.WriteLine($"Output Folder: {outputFolder}");
Console.WriteLine();

// Create export orchestrator
var orchestrator = new ExportOrchestrator(connectionString);

// Define sheets (stored procedures to export)
var sheets = new List<SheetDefinition>
{
    new()
    {
        StoredProcedureName = "usp_GetSalesReport",
        SheetName = "Sales Report",
        Parameters = new Dictionary<string, object>
        {
            { "@StartDate", new DateTime(2024, 1, 1) },
            { "@EndDate", new DateTime(2024, 12, 31) }
        }
    },
    new()
    {
        StoredProcedureName = "usp_GetCustomerList",
        SheetName = "Customers",
        Parameters = null
    },
    new()
    {
        StoredProcedureName = "usp_GetInventoryStatus",
        SheetName = "Inventory",
        Parameters = new Dictionary<string, object>
        {
            { "@WarehouseId", 101 },
            { "@IncludeOutOfStock", true }
        }
    }
};

// Show available formats
Console.WriteLine("Available export formats:");
var formats = DataExporterFactory.GetAvailableFormats().ToList();
for (int i = 0; i < formats.Count; i++)
{
    Console.WriteLine($"  {i + 1}. {formats[i]}");
}
Console.WriteLine();

Console.Write("Select export format (1-{0}): ", formats.Count);
var selection = Console.ReadLine();
if (!int.TryParse(selection, out var formatIndex) || formatIndex < 1 || formatIndex > formats.Count)
{
    Console.WriteLine("Invalid selection. Using Excel as default.");
    formatIndex = 1;
}

var selectedFormat = formats[formatIndex - 1];
Console.WriteLine($"Selected format: {selectedFormat}");
Console.WriteLine();

// Define export options
var options = new ExportOptions
{
    OutputFolder = outputFolder,
    FileNamePrefix = fileNamePrefix,
    Format = selectedFormat,
    IncludeTimestamp = true,
    AutoFitColumns = true,
    FreezeHeaderRow = true
};

try
{
    Console.WriteLine($"Starting {selectedFormat} export process...");
    Console.WriteLine($"Exporting {sheets.Count} stored procedures...");
    Console.WriteLine();

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    // Execute export
    var filePath = await orchestrator.ExecuteExportAsync(sheets, options);

    stopwatch.Stop();

    Console.WriteLine("✓ Export completed successfully!");
    Console.WriteLine($"  File: {filePath}");
    Console.WriteLine($"  Duration: {stopwatch.Elapsed.TotalSeconds:F2} seconds");
    Console.WriteLine();

    // Optional: Open file
    Console.Write("Open file? (y/n): ");
    var response = Console.ReadLine();
    if (response?.Trim().Equals("y", StringComparison.OrdinalIgnoreCase) == true)
    {
        OpenFile(filePath);
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"✗ Export failed: {ex.Message}");
    Console.ResetColor();

    if (ex.InnerException is not null)
    {
        Console.WriteLine($"  Inner exception: {ex.InnerException.Message}");
    }

    Environment.Exit(1);
}

// Demonstrate both formats
Console.WriteLine();
Console.WriteLine("--- Demonstrating Both Formats ---");
Console.WriteLine();

await DemonstrateFormat(orchestrator, sheets, outputFolder, fileNamePrefix, ExportFormat.Excel);
await DemonstrateFormat(orchestrator, sheets, outputFolder, fileNamePrefix, ExportFormat.Csv);

Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();

static async Task DemonstrateFormat(
    ExportOrchestrator orchestrator,
    List<SheetDefinition> sheets,
    string outputFolder,
    string fileNamePrefix,
    ExportFormat format)
{
    try
    {
        Console.WriteLine($"Exporting to {format}...");
        var options = new ExportOptions
        {
            OutputFolder = outputFolder,
            FileNamePrefix = $"{fileNamePrefix}_{format}",
            Format = format,
            IncludeTimestamp = true,
            AutoFitColumns = true,
            FreezeHeaderRow = true
        };

        var filePath = await orchestrator.ExecuteExportAsync(sheets, options);
        Console.WriteLine($"  ✓ {format} export: {Path.GetFileName(filePath)}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ✗ {format} export failed: {ex.Message}");
    }
}

static string MaskConnectionString(string connectionString)
{
    var parts = connectionString.Split(';');
    var masked = parts.Select(p =>
    {
        if (p.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
            p.Contains("Pwd", StringComparison.OrdinalIgnoreCase))
        {
            return p.Split('=')[0] + "=*****";
        }
        return p;
    });
    return string.Join("; ", masked);
}

static void OpenFile(string filePath)
{
    try
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        };
        System.Diagnostics.Process.Start(psi);
        Console.WriteLine("✓ File opened in default application");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Could not open file: {ex.Message}");
    }
}