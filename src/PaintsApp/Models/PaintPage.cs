namespace PaintsApp.Models;

public sealed record PaintPage(List<Paint> Items, int TotalCount);

public sealed record PaintFilterOptions(
    List<string> ColorGroups,
    List<string> Types,
    List<string> Brands);

public sealed record PaintImportResult(int Added, int Updated, int Skipped);
