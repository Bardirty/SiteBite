using Microsoft.EntityFrameworkCore;
using SiteBite.Analytics.Api.Entities;

namespace SiteBite.Analytics.Api.Persistence;

public sealed class AnalyticsDbContext(
    DbContextOptions<AnalyticsDbContext> options)
    : DbContext(options)
{
    public DbSet<ClickEvent> ClickEvents => Set<ClickEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ClickEvent>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .ValueGeneratedNever();

            entity.Property(x => x.LinkId)
                .IsRequired();

            entity.Property(x => x.OccurredAtUtc)
                .IsRequired();

            entity.Property(x => x.ReferrerDomain)
                .HasMaxLength(255);

            entity.HasIndex(x => x.LinkId);

            entity.HasIndex(x => x.OccurredAtUtc);
        });
    }
}