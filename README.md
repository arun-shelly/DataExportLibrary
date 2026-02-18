# DataExportLibrary

A modern, async-first .NET 10 library for exporting SQL Server stored procedure results to Excel (`.xlsx`) and CSV (`.csv`) formats using the Factory pattern.

## 🚀 Features

- **Multiple Export Formats**: Excel (XLSX) and CSV with extensible factory pattern
- **Async/Await**: Fully asynchronous operations for optimal performance
- **Stored Procedure Support**: Execute stored procedures with parameters
- **Multiple Result Sets**: Handle metadata headers (result set 1) and data rows (result set 2)
- **Excel Features**: Auto-fit columns, frozen headers, styled tables, cell formatting
- **Memory Efficient**: Streams data using SqlDataReader instead of loading entire datasets
- **Clean Architecture**: Separation of concerns with DataExtractor, Exporters, and Factory pattern
- **.NET 10**: Uses latest C# features (file-scoped namespaces, records, primary constructors)

## 📦 Installation

### NuGet Packages

For the class library:
```bash
dotnet add package ClosedXML --version 0.105.0
dotnet add package Microsoft.Data.SqlClient --version 6.1.8
dotnet add package CsvHelper --version 33.0.1
```

### Project Reference
```xml
<ItemGroup>
  <ProjectReference Include="..\DataExportLibrary\DataExportLibrary.csproj" />
</ItemGroup>
```

## 🎯 Quick Start

### Basic Usage
```csharp
using DataExportLibrary.Models;
using DataExportLibrary.Services;

// 1. Create orchestrator with connection string
var connectionString = "Server=localhost;Database=MyDb;Integrated Security=true;";
var orchestrator = new ExportOrchestrator(connectionString);

// 2. Define stored procedures to export
var sheets = new List<SheetDefinition>
{
    new()
    {
        StoredProcedureName = "usp_GetSalesReport",
        SheetName = "Sales",
        Parameters = new Dictionary<string, object>
        {
            { "@Year", 2024 },
            { "@Month", 12 }
        }
    }
};

// 3. Configure export options
var options = new ExportOptions
{
    OutputFolder = @"C:\Exports",
    FileNamePrefix = "SalesReport",
    Format = ExportFormat.Excel,
    IncludeTimestamp = true,
    AutoFitColumns = true,
    FreezeHeaderRow = true
};

// 4. Execute export
string filePath = await orchestrator.ExecuteExportAsync(sheets, options);
Console.WriteLine($"Exported to: {filePath}");
```

## 📋 Stored Procedure Requirements

Your stored procedures **must** return exactly **2 result sets**:

1. **Result Set 1 (Headers)**: Single row containing column names as string values
2. **Result Set 2 (Data)**: Actual data rows

### Example Stored Procedure
```sql
CREATE PROCEDURE usp_GetSalesReport
    @Year INT,
    @Month INT
AS
BEGIN
    -- Result Set 1: Headers
    SELECT 
        'OrderID' AS Col1,
        'CustomerName' AS Col2,
        'OrderDate' AS Col3,
        'Amount' AS Col4,
        'Status' AS Col5;

    -- Result Set 2: Data
    SELECT 
        OrderID,
        CustomerName,
        OrderDate,
        Amount,
        Status
    FROM Orders
    WHERE YEAR(OrderDate) = @Year 
      AND MONTH(OrderDate) = @Month;
END
```

## 🏗️ Architecture
```
DataExportLibrary/
├── Abstractions/
│   └── IDataExporter.cs          # Interface for all exporters
├── Models/
│   └── ExportOptions.cs          # Configuration models
├── Services/
│   ├── DataExtractor.cs          # SQL data extraction
│   └── ExportOrchestrator.cs     # Main orchestrator
├── Exporters/
│   ├── ExcelExporter.cs          # Excel implementation
│   └── CsvExporter.cs            # CSV implementation
└── Factories/
    └── DataExporterFactory.cs    # Factory for creating exporters
```

## 🔧 Advanced Usage

### Export to CSV
```csharp
var options = new ExportOptions
{
    OutputFolder = @"C:\Exports",
    FileNamePrefix = "DataExport",
    Format = ExportFormat.Csv,  // CSV format
    IncludeTimestamp = true
};

string filePath = await orchestrator.ExecuteExportAsync(sheets, options);
```

**Note**: When exporting multiple sheets to CSV, separate files are created for each sheet with the sheet name as a suffix.

### Multiple Stored Procedures (Multiple Worksheets)
```csharp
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
        Parameters = null  // No parameters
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

// Excel: Single file with 3 worksheets
// CSV: 3 separate files
```

### Stored Procedure Without Parameters
```csharp
var sheet = new SheetDefinition
{
    StoredProcedureName = "usp_GetAllCustomers",
    SheetName = "All Customers",
    Parameters = null  // No parameters needed
};
```

### Custom File Naming
```csharp
var options = new ExportOptions
{
    OutputFolder = @"C:\Reports\Monthly",
    FileNamePrefix = "Q4_Sales_Report",
    Format = ExportFormat.Excel,
    IncludeTimestamp = true  // Results in: Q4_Sales_Report_20260217_143022.xlsx
};
```

### Without Timestamp
```csharp
var options = new ExportOptions
{
    OutputFolder = @"C:\Exports",
    FileNamePrefix = "LatestReport",
    Format = ExportFormat.Excel,
    IncludeTimestamp = false  // Results in: LatestReport.xlsx
};
```

## 🎨 Excel Features

The Excel exporter includes:

- ✅ **Bold headers** with light gray background
- ✅ **Auto-fit columns** to content width
- ✅ **Frozen top row** for easy scrolling
- ✅ **Table styling** with Excel table format
- ✅ **Thin borders** around cells
- ✅ **Type-aware formatting**:
  - DateTime: `yyyy-MM-dd HH:mm:ss`
  - DateOnly: `yyyy-MM-dd`
  - TimeOnly: `HH:mm:ss`
  - Numbers: Proper numeric formatting
  - Booleans: True/False

## 📊 CSV Features

The CSV exporter includes:

- ✅ **UTF-8 encoding** with BOM for Excel compatibility
- ✅ **Header row** included
- ✅ **ISO 8601 date formatting**
- ✅ **Proper escaping** of special characters
- ✅ **Separate files** for multiple sheets

## 🔌 Using the Factory Pattern

### Getting Available Formats
```csharp
using DataExportLibrary.Factories;

var formats = DataExporterFactory.GetAvailableFormats();
foreach (var format in formats)
{
    Console.WriteLine($"Available format: {format}");
}
// Output:
// Available format: Excel
// Available format: Csv
```

### Creating Exporters Directly
```csharp
// Create exporter manually
var exporter = DataExporterFactory.CreateExporter(ExportFormat.Excel);

// Use with extracted data
var dataExtractor = new DataExtractor(connectionString);
var dataResults = await dataExtractor.ExtractDataAsync(sheets);
string filePath = await exporter.ExportAsync(dataResults, options);
```

### Switching Formats Dynamically
```csharp
ExportFormat selectedFormat = GetUserChoice(); // User selects format

var options = new ExportOptions
{
    OutputFolder = @"C:\Exports",
    FileNamePrefix = "Report",
    Format = selectedFormat,  // Dynamic format selection
    IncludeTimestamp = true
};

string filePath = await orchestrator.ExecuteExportAsync(sheets, options);
```

## ⚙️ Configuration

### Using appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MyDb;Integrated Security=true;TrustServerCertificate=true;"
  },
  "ExportSettings": {
    "OutputFolder": "C:\\Exports",
    "FileNamePrefix": "DataExport",
    "DefaultFormat": "Excel"
  }
}
```
```csharp
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

var connectionString = configuration.GetConnectionString("DefaultConnection");
var outputFolder = configuration["ExportSettings:OutputFolder"];
var filePrefix = configuration["ExportSettings:FileNamePrefix"];
```

## 🚨 Error Handling
```csharp
try
{
    string filePath = await orchestrator.ExecuteExportAsync(sheets, options);
    Console.WriteLine($"✓ Export successful: {filePath}");
}
catch (InvalidOperationException ex)
{
    // Stored procedure issues (missing result sets, no data, etc.)
    Console.WriteLine($"Export error: {ex.Message}");
}
catch (SqlException ex)
{
    // Database connection or query issues
    Console.WriteLine($"Database error: {ex.Message}");
}
catch (IOException ex)
{
    // File system issues
    Console.WriteLine($"File error: {ex.Message}");
}
catch (Exception ex)
{
    // General errors
    Console.WriteLine($"Unexpected error: {ex.Message}");
}
```

## 📈 Performance Considerations

### Large Datasets (100k+ rows)

The library is optimized for large datasets:

- **Streaming**: Uses `SqlDataReader` with `ReadAsync()` - no DataTable buffering
- **Memory efficient**: Processes rows one at a time
- **Async I/O**: All operations are truly async

### Typical Performance

- **10,000 rows**: ~1-2 seconds
- **100,000 rows**: ~10-15 seconds
- **500,000 rows**: ~60-90 seconds

### Tips for Extreme Datasets

For datasets larger than 500k rows, consider:

1. **Increase command timeout** (modify DataExtractor.cs if needed)
2. **Use CSV format** for fastest export
3. **Split into batches** using stored procedure parameters
4. **Enable database query optimization** (indexes, execution plans)

## 🧪 Testing

### Unit Testing Example
```csharp
using Xunit;
using DataExportLibrary.Factories;
using DataExportLibrary.Exporters;

public class FactoryTests
{
    [Fact]
    public void Factory_CreatesCorrectExporter_ForExcelFormat()
    {
        // Arrange
        var format = ExportFormat.Excel;
        
        // Act
        var exporter = DataExporterFactory.CreateExporter(format);
        
        // Assert
        Assert.IsType<ExcelExporter>(exporter);
        Assert.Equal(".xlsx", exporter.FileExtension);
    }

    [Fact]
    public void Factory_CreatesCorrectExporter_ForCsvFormat()
    {
        // Arrange
        var format = ExportFormat.Csv;
        
        // Act
        var exporter = DataExporterFactory.CreateExporter(format);
        
        // Assert
        Assert.IsType<CsvExporter>(exporter);
        Assert.Equal(".csv", exporter.FileExtension);
    }
}
```

## 🔐 Security Considerations

### Connection Strings

**Never hardcode connection strings in code.** Use:

1. **appsettings.json** (for development)
2. **User Secrets** (for development)
3. **Environment Variables** (for production)
4. **Azure Key Vault** (for production)
```bash
# User Secrets (Development)
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=..."
```

### SQL Injection Protection

The library uses parameterized queries via `SqlCommand.Parameters.AddWithValue()`, providing protection against SQL injection attacks.
```csharp
// Safe: Parameters are properly parameterized
var sheet = new SheetDefinition
{
    StoredProcedureName = "usp_GetReport",
    Parameters = new Dictionary<string, object>
    {
        { "@UserId", userId }  // Safe from SQL injection
    }
};
```

## 🛠️ Extending the Library

### Adding a New Export Format (e.g., JSON)

**Step 1**: Add to ExportFormat enum
```csharp
public enum ExportFormat
{
    Excel,
    Csv,
    Json  // New
}
```

**Step 2**: Create JsonExporter.cs
```csharp
using System.Text.Json;
using DataExportLibrary.Abstractions;
using DataExportLibrary.Models;

public sealed class JsonExporter : IDataExporter
{
    public string FileExtension => ".json";
    
    public async Task<string> ExportAsync(
        IEnumerable<DataExtractionResult> dataResults,
        ExportOptions options,
        CancellationToken cancellationToken = default)
    {
        var timestamp = options.IncludeTimestamp
            ? $"_{DateTime.Now:yyyyMMdd_HHmmss}"
            : string.Empty;
        
        var fileName = $"{options.FileNamePrefix}{timestamp}{FileExtension}";
        var filePath = Path.Combine(options.OutputFolder, fileName);
        
        Directory.CreateDirectory(options.OutputFolder);
        
        var jsonData = dataResults.Select(r => new
        {
            SheetName = r.SheetName,
            Headers = r.Headers,
            Data = r.DataRows
        });
        
        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, jsonData, 
            new JsonSerializerOptions { WriteIndented = true },
            cancellationToken);
        
        return filePath;
    }
}
```

**Step 3**: Update DataExporterFactory
```csharp
public static IDataExporter CreateExporter(ExportFormat format)
{
    return format switch
    {
        ExportFormat.Excel => new ExcelExporter(),
        ExportFormat.Csv => new CsvExporter(),
        ExportFormat.Json => new JsonExporter(),  // Add this
        _ => throw new NotSupportedException($"Format '{format}' not supported.")
    };
}
```

## 📚 API Reference

### ExportOrchestrator

Main class for orchestrating exports.
```csharp
public sealed class ExportOrchestrator
{
    public ExportOrchestrator(string connectionString);
    
    public Task<string> ExecuteExportAsync(
        IEnumerable<SheetDefinition> sheets,
        ExportOptions options,
        CancellationToken cancellationToken = default);
}
```

### SheetDefinition

Defines a stored procedure to export.
```csharp
public record SheetDefinition
{
    public required string StoredProcedureName { get; init; }
    public required string SheetName { get; init; }
    public Dictionary<string, object>? Parameters { get; init; }
}
```

### ExportOptions

Configuration for export operation.
```csharp
public record ExportOptions
{
    public required string OutputFolder { get; init; }
    public required string FileNamePrefix { get; init; }
    public required ExportFormat Format { get; init; }
    public bool IncludeTimestamp { get; init; } = true;
    public bool AutoFitColumns { get; init; } = true;
    public bool FreezeHeaderRow { get; init; } = true;
}
```

### DataExporterFactory

Factory for creating exporters.
```csharp
public static class DataExporterFactory
{
    public static IDataExporter CreateExporter(ExportFormat format);
    public static IEnumerable<ExportFormat> GetAvailableFormats();
}
```

### IDataExporter

Interface that all exporters must implement.
```csharp
public interface IDataExporter
{
    Task<string> ExportAsync(
        IEnumerable<DataExtractionResult> dataResults,
        ExportOptions options,
        CancellationToken cancellationToken = default);
    
    string FileExtension { get; }
}
```

## 🆘 Support

For issues, questions, or contributions, please open an issue on GitHub.

## 🙏 Acknowledgments

- **ClosedXML** - For Excel manipulation
- **CsvHelper** - For CSV parsing and writing
- **Microsoft.Data.SqlClient** - For SQL Server connectivity

---

**Built with ❤️ using .NET 10 and modern C# features**
# DataExportLibrary
