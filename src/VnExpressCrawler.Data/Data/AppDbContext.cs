using Microsoft.EntityFrameworkCore;
using VnExpressCrawler.Data.Models;

namespace VnExpressCrawler.Data.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Article> Articles => Set<Article>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Title)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(a => a.Description)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(a => a.Content)
                .IsRequired()
                .HasColumnType("longtext");

            entity.Property(a => a.Url)
                .IsRequired()
                .HasMaxLength(1000);

            entity.HasIndex(a => a.Url)
                .IsUnique();

            entity.Property(a => a.CrawledAt)
                .IsRequired();
        });
    }
}
