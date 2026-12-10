using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Data;

public class VeterinerKlinikDbContext : DbContext
{
    public VeterinerKlinikDbContext(DbContextOptions<VeterinerKlinikDbContext> options)
        : base(options)
    {
    }

    public DbSet<Sahip> Sahipler => Set<Sahip>();
    public DbSet<Hayvan> Hayvanlar => Set<Hayvan>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Hayvan>(e =>
        {
            e.Property(h => h.Kilo).HasPrecision(6, 2);
            e.HasOne(h => h.Sahip)
                .WithMany(s => s.Hayvanlar)
                .HasForeignKey(h => h.SahipId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AsiKaydi>(e =>
        {
            e.HasOne(a => a.Hayvan)
                .WithMany(h => h.AsiKayitlari)
                .HasForeignKey(a => a.HayvanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Hizmet>(e =>
        {
            e.Property(h => h.Ucret).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Randevu>(e =>
        {
            e.Property(r => r.Durum)
                .HasConversion<string>()
                .HasMaxLength(20);

            e.HasOne(r => r.Hayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan veteriner ve hizmet silinemesin
            e.HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Çakışma kontrolü sorguları için
            e.HasIndex(r => new { r.VeterinerId, r.Tarih });
        });
    }
}
