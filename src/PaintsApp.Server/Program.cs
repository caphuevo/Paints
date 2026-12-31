using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PaintsApp.Data;
using PaintsApp.Models;
using PaintsApp.Server.Services;

var builder = WebApplication.CreateBuilder(args);
var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDirectory);
var databasePath = Path.Combine(dataDirectory, "paints.db");

builder.Services.AddDbContext<PaintDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddScoped<ExcelImportService>();
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<PaintDbContext>();
    await database.Database.EnsureCreatedAsync();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseAntiforgery();

var paints = app.MapGroup("/api/paints");

app.MapGet("/api/antiforgery", (Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery, HttpContext context) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new { requestToken = tokens.RequestToken });
});

paints.MapGet("/", async (
    int? pageNumber,
    int? pageSize,
    string? searchTerm,
    string? colorGroupFilter,
    string? typeFilter,
    string? brandFilter,
    PaintDbContext database,
    CancellationToken cancellationToken) =>
{
    var page = Math.Max(1, pageNumber ?? 1);
    var size = Math.Clamp(pageSize ?? 20, 1, 100);
    var query = database.Paints.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(searchTerm))
    {
        var pattern = $"%{EscapeLike(searchTerm.Trim())}%";
        query = query.Where(p =>
            EF.Functions.Like(p.PaintName, pattern, "\\") ||
            EF.Functions.Like(p.ColorCode, pattern, "\\") ||
            EF.Functions.Like(p.Brand, pattern, "\\") ||
            EF.Functions.Like(p.Type, pattern, "\\") ||
            EF.Functions.Like(p.ColorGroup, pattern, "\\") ||
            (p.AlternatePaintName != null && EF.Functions.Like(p.AlternatePaintName, pattern, "\\")));
    }

    if (!string.IsNullOrWhiteSpace(colorGroupFilter))
    {
        query = query.Where(p => p.ColorGroup == colorGroupFilter);
    }
    if (!string.IsNullOrWhiteSpace(typeFilter))
    {
        query = query.Where(p => p.Type == typeFilter);
    }
    if (!string.IsNullOrWhiteSpace(brandFilter))
    {
        query = query.Where(p => p.Brand == brandFilter);
    }

    var totalCount = await query.CountAsync(cancellationToken);
    var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / size));
    page = Math.Min(page, totalPages);
    var items = await query
        .OrderBy(p => p.Brand)
        .ThenBy(p => p.PaintName)
        .ThenBy(p => p.Id)
        .Skip((page - 1) * size)
        .Take(size)
        .ToListAsync(cancellationToken);

    return Results.Ok(new PaintPage(items, totalCount));
});

paints.MapGet("/filters", async (PaintDbContext database, CancellationToken cancellationToken) =>
{
    var options = new PaintFilterOptions(
        await database.Paints.AsNoTracking().Where(p => p.ColorGroup != "")
            .Select(p => p.ColorGroup).Distinct().OrderBy(value => value).ToListAsync(cancellationToken),
        await database.Paints.AsNoTracking().Where(p => p.Type != "")
            .Select(p => p.Type).Distinct().OrderBy(value => value).ToListAsync(cancellationToken),
        await database.Paints.AsNoTracking().Where(p => p.Brand != "")
            .Select(p => p.Brand).Distinct().OrderBy(value => value).ToListAsync(cancellationToken));
    return Results.Ok(options);
});

paints.MapGet("/{id:int}", async (int id, PaintDbContext database, CancellationToken cancellationToken) =>
    await database.Paints.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
        is { } paint ? Results.Ok(paint) : Results.NotFound());

paints.MapPost("/", async (Paint paint, PaintDbContext database, CancellationToken cancellationToken) =>
{
    var errors = Validate(paint);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    paint.Id = 0;
    paint.PaintName = paint.PaintName.Trim();
    paint.ColorCode = paint.ColorCode.Trim();
    paint.Brand = paint.Brand.Trim();
    paint.AlternatePaintName = paint.AlternatePaintName?.Trim();
    paint.Type = paint.Type.Trim();
    paint.ColorGroup = paint.ColorGroup.Trim();
    database.Paints.Add(paint);
    await database.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/paints/{paint.Id}", paint);
});

paints.MapPut("/{id:int}", async (
    int id,
    Paint paint,
    PaintDbContext database,
    CancellationToken cancellationToken) =>
{
    if (id != paint.Id)
    {
        return Results.BadRequest("The route ID does not match the paint ID.");
    }

    var errors = Validate(paint);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var existing = await database.Paints.FindAsync([id], cancellationToken);
    if (existing is null)
    {
        return Results.NotFound();
    }

    existing.PaintName = paint.PaintName.Trim();
    existing.ColorCode = paint.ColorCode.Trim();
    existing.Brand = paint.Brand.Trim();
    existing.Size = paint.Size;
    existing.AlternatePaintName = paint.AlternatePaintName?.Trim();
    existing.Type = paint.Type.Trim();
    existing.ColorGroup = paint.ColorGroup.Trim();
    await database.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
});

paints.MapDelete("/{id:int}", async (int id, PaintDbContext database, CancellationToken cancellationToken) =>
{
    var paint = await database.Paints.FindAsync([id], cancellationToken);
    if (paint is null)
    {
        return Results.NotFound();
    }

    database.Paints.Remove(paint);
    await database.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
});

paints.MapPost("/import", async (
    IFormFile file,
    PaintDbContext database,
    ExcelImportService importer,
    CancellationToken cancellationToken) =>
{
    if (file.Length == 0 || file.Length > 10 * 1024 * 1024)
    {
        return Results.BadRequest("Choose a non-empty .xlsx file smaller than 10 MB.");
    }
    if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Only .xlsx workbooks are supported.");
    }

    try
    {
        await using var stream = file.OpenReadStream();
        var result = await importer.ImportAsync(stream, database, cancellationToken);
        return Results.Ok(result);
    }
    catch (InvalidDataException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});

app.MapFallbackToFile("index.html");
await app.RunAsync();

static Dictionary<string, string[]> Validate(Paint paint)
{
    var validationResults = new List<ValidationResult>();
    Validator.TryValidateObject(paint, new ValidationContext(paint), validationResults, validateAllProperties: true);

    return validationResults
        .SelectMany(result => result.MemberNames.DefaultIfEmpty(string.Empty)
            .Select(member => (member, error: result.ErrorMessage ?? "The value is invalid.")))
        .GroupBy(item => item.member)
        .ToDictionary(group => group.Key, group => group.Select(item => item.error).ToArray());
}

static string EscapeLike(string value) =>
    value.Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
