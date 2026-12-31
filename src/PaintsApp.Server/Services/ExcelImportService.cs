using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PaintsApp.Data;
using PaintsApp.Models;

namespace PaintsApp.Server.Services;

public sealed class ExcelImportService
{
    private static readonly string[] ExpectedHeaders =
    [
        "Nom",
        "Referència",
        "Marca",
        "Tamany (ml)",
        "Nom Alternatiu",
        "Tipus",
        "Grup"
    ];

    public async Task<PaintImportResult> ImportAsync(
        Stream stream,
        PaintDbContext database,
        CancellationToken cancellationToken)
    {
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault(sheet =>
            string.Equals(sheet.Name, "Colors", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("The workbook must contain a 'Colors' worksheet.");
        var columns = GetColumns(worksheet);
        var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1) ?? [];
        var existingPaints = await database.Paints.ToListAsync(cancellationToken);
        var byIdentity = existingPaints
            .GroupBy(IdentityKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var added = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row.Cells(1, columns.Values.Max()).All(cell => cell.IsEmpty()))
            {
                skipped++;
                continue;
            }

            var paint = new Paint
            {
                PaintName = ReadText(row.Cell(columns["Nom"])),
                ColorCode = ReadText(row.Cell(columns["Referència"])),
                Brand = ReadText(row.Cell(columns["Marca"])),
                Size = ReadSize(row.Cell(columns["Tamany (ml)"])),
                AlternatePaintName = ReadText(row.Cell(columns["Nom Alternatiu"])),
                Type = ReadText(row.Cell(columns["Tipus"])),
                ColorGroup = ReadText(row.Cell(columns["Grup"]))
            };

            if (string.IsNullOrWhiteSpace(paint.PaintName))
            {
                skipped++;
                continue;
            }

            var identity = IdentityKey(paint);
            if (byIdentity.TryGetValue(identity, out var existing))
            {
                CopyValues(paint, existing);
                updated++;
            }
            else
            {
                database.Paints.Add(paint);
                byIdentity.Add(identity, paint);
                added++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        return new PaintImportResult(added, updated, skipped);
    }

    private static Dictionary<string, int> GetColumns(IXLWorksheet worksheet)
    {
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in worksheet.Row(1).CellsUsed())
        {
            var header = cell.GetString().Trim();
            if (!headers.TryAdd(header, cell.Address.ColumnNumber))
            {
                throw new InvalidDataException($"Duplicate Colors column: '{header}'.");
            }
        }

        var missing = ExpectedHeaders.Where(header => !headers.ContainsKey(header)).ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidDataException($"Missing expected Colors columns: {string.Join(", ", missing)}.");
        }

        return ExpectedHeaders.ToDictionary(header => header, header => headers[header], StringComparer.OrdinalIgnoreCase);
    }

    private static string ReadText(IXLCell cell) => cell.GetString().Trim();

    private static int? ReadSize(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (!cell.TryGetValue<int>(out var size) || size < 0)
        {
            throw new InvalidDataException($"The size in cell {cell.Address} must be a non-negative whole number.");
        }

        return size;
    }

    private static string IdentityKey(Paint paint)
        => $"{paint.Brand.Trim()}\u001f{paint.PaintName.Trim()}\u001f{paint.ColorCode.Trim()}";

    private static void CopyValues(Paint source, Paint destination)
    {
        destination.PaintName = source.PaintName;
        destination.ColorCode = source.ColorCode;
        destination.Brand = source.Brand;
        destination.Size = source.Size;
        destination.AlternatePaintName = source.AlternatePaintName;
        destination.Type = source.Type;
        destination.ColorGroup = source.ColorGroup;
    }
}
