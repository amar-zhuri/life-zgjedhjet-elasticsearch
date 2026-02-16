using Microsoft.EntityFrameworkCore;
using Zgjedhjet.Api.Models;

namespace Zgjedhjet.Api.Data;

public sealed class ZgjedhjetDbContext(DbContextOptions<ZgjedhjetDbContext> options) : DbContext(options)
{
    public DbSet<ZgjedhjaRecord> Zgjedhjet => Set<ZgjedhjaRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var zgjedhja = modelBuilder.Entity<ZgjedhjaRecord>();
        zgjedhja.HasKey(x => x.Id);
        zgjedhja.HasIndex(x => x.Viti);
        zgjedhja.HasIndex(x => x.Komuna);
        zgjedhja.HasIndex(x => x.Subjekti);
        zgjedhja.Property(x => x.Komuna).HasMaxLength(120).IsRequired();
        zgjedhja.Property(x => x.Subjekti).HasMaxLength(180).IsRequired();
        zgjedhja.Property(x => x.Kandidati).HasMaxLength(180).IsRequired();
        zgjedhja.Property(x => x.Gjinia).HasMaxLength(20);
    }
}
