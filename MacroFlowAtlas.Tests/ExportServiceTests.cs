using ClosedXML.Excel;
using MacroFlowAtlas.Controllers;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MacroFlowAtlas.Tests;

public class ExportServiceTests
{
    private static async Task<AppDbContext> CreateFullSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await DbUtil.EnsureDatabaseReadyAsync(db);
        await MacroSeeder.SeedAsync(db);
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        await ProductCatalogSeeder.SeedAsync(db);
        return db;
    }

    [Fact]
    public async Task ExportExcel_ProducesMultiSheetWorkbook_WithExpectedDomainCoverage()
    {
        await using var db = await CreateFullSeededContextAsync();
        var svc = new MacroExportService(db);

        var bytes = await svc.ExportExcelAsync();
        Assert.True(bytes.Length > 4);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);

        Assert.True(wb.Worksheets.Contains("9 Ngành Vĩ mô"));
        Assert.True(wb.Worksheets.Contains("45 Tiểu ngành"));
        Assert.True(wb.Worksheets.Contains("Dự báo 2026-2036"));
        Assert.True(wb.Worksheets.Contains("46 Quốc gia & Khu vực"));

        Assert.Equal(9, wb.Worksheet("9 Ngành Vĩ mô").RowsUsed().Count() - 1);
        Assert.True(wb.Worksheet("45 Tiểu ngành").RowsUsed().Count() - 1 >= 28);
        Assert.True(wb.Worksheet("46 Quốc gia & Khu vực").RowsUsed().Count() - 1 >= 46);
    }

    [Fact]
    public async Task ExportPdf_ProducesValidPdfHeader_ViaController()
    {
        await using var db = await CreateFullSeededContextAsync();
        var svc = new MacroExportService(db);
        var ctrl = new ExportController(svc);

        var result = await ctrl.ExportPdf(CancellationToken.None) as FileContentResult;
        Assert.NotNull(result);
        Assert.Equal("application/pdf", result!.ContentType);
        var bytes = result.FileContents;
        Assert.True(bytes.Length > 100);
        var header = System.Text.Encoding.ASCII.GetString(bytes, 0, 5);
        Assert.Equal("%PDF-", header);
    }
}
