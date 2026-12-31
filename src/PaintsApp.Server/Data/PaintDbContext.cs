using Microsoft.EntityFrameworkCore;
using PaintsApp.Models;

namespace PaintsApp.Data;

public sealed class PaintDbContext(DbContextOptions<PaintDbContext> options) : DbContext(options)
{
    public DbSet<Paint> Paints => Set<Paint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var paint = modelBuilder.Entity<Paint>();
        paint.ToTable("Paints");
        paint.HasKey(item => item.Id);
        paint.Property(item => item.PaintName).IsRequired().HasMaxLength(200);
        paint.Property(item => item.ColorCode).IsRequired().HasMaxLength(50);
        paint.Property(item => item.Brand).IsRequired().HasMaxLength(150);
        paint.Property(item => item.AlternatePaintName).HasMaxLength(200);
        paint.Property(item => item.Type).IsRequired().HasMaxLength(100);
        paint.Property(item => item.ColorGroup).IsRequired().HasMaxLength(100);
        paint.HasIndex(item => item.Brand);
        paint.HasIndex(item => item.Type);
        paint.HasIndex(item => item.ColorGroup);
        paint.HasIndex(item => item.PaintName);
    }
}
