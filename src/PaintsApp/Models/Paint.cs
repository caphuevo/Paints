using System.ComponentModel.DataAnnotations;

namespace PaintsApp.Models;

public class Paint
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string PaintName { get; set; } = string.Empty;

    [StringLength(50)]
    public string ColorCode { get; set; } = string.Empty;

    [StringLength(150)]
    public string Brand { get; set; } = string.Empty;

    [Range(0, 100000)]
    public int? Size { get; set; }

    [StringLength(200)]
    public string? AlternatePaintName { get; set; }

    [StringLength(100)]
    public string Type { get; set; } = string.Empty;

    [StringLength(100)]
    public string ColorGroup { get; set; } = string.Empty;
}