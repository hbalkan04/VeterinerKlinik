using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Data;

public class VeterinerKlinikDbContext : IdentityDbContext<Kullanici>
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
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolarının (AspNetUsers, AspNetRoles...) ayarları için şart
        base.OnModelCreating(modelBuilder);

        // Bir kullanıcı en fazla bir sahip / bir veteriner kaydına bağlanır
        modelBuilder.Entity<Sahip>(e =>
        {
            e.HasOne(s => s.Kullanici)
                .WithOne()
                .HasForeignKey<Sahip>(s => s.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Veteriner>(e =>
        {
            e.HasOne(v => v.Kullanici)
                .WithOne()
                .HasForeignKey<Veteriner>(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });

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

        modelBuilder.Entity<VeterinerMusaitlik>(e =>
        {
            e.Property(m => m.Gun).HasConversion<string>().HasMaxLength(10);
            e.HasOne(m => m.Veteriner)
                .WithMany(v => v.Musaitlikler)
                .HasForeignKey(m => m.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => new { m.VeterinerId, m.Gun });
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
