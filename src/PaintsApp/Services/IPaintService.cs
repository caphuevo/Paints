using PaintsApp.Models;

namespace PaintsApp.Services;

/// <summary>
/// Interface for paint service operations.
/// </summary>
public interface IPaintService
{
    /// <summary>
    /// Gets all paints with optional filtering and pagination.
    /// </summary>
    /// <param name="pageNumber">The page number (1-based).</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="searchTerm">Optional search term for filtering.</param>
    /// <param name="colorGroupFilter">Optional color group filter.</param>
    /// <param name="typeFilter">Optional type filter.</param>
    /// <param name="brandFilter">Optional brand filter.</param>
    /// <returns>A task that represents the asynchronous operation containing the matching paint page.</returns>
    Task<(List<Paint> Items, int TotalCount)> GetPaintsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        string? searchTerm = null,
        string? colorGroupFilter = null,
        string? typeFilter = null,
        string? brandFilter = null);

    /// <summary>
    /// Gets a paint by its identifier.
    /// </summary>
    /// <param name="id">The paint identifier.</param>
    /// <returns>A task that represents the asynchronous operation containing the paint.</returns>
    Task<Paint?> GetByIdAsync(int id);

    /// <summary>
    /// Adds a new paint.
    /// </summary>
    /// <param name="paint">The paint to add.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task AddAsync(Paint paint);

    /// <summary>
    /// Updates an existing paint.
    /// </summary>
    /// <param name="paint">The paint to update.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task UpdateAsync(Paint paint);

    /// <summary>
    /// Deletes a paint.
    /// </summary>
    /// <param name="id">The paint identifier to delete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task DeleteAsync(int id);

    /// <summary>
    /// Gets the distinct values used by the paint filters.
    /// </summary>
    Task<PaintFilterOptions> GetFilterOptionsAsync();

    /// <summary>
    /// Imports or updates paints from an Excel workbook.
    /// </summary>
    Task<PaintImportResult> ImportExcelAsync(Stream stream, string fileName);
}