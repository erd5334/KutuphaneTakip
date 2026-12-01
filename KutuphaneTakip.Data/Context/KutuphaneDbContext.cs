using KutuphaneTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Data.Context;

/// <summary>
/// SQLite ve PostgreSQL sağlayıcılarıyla uyumlu ana EF Core DbContext sınıfı.
/// </summary>
public class KutuphaneDbContext : DbContext
{
    public KutuphaneDbContext(DbContextOptions<KutuphaneDbContext> options) : base(options)
    {
    }

    public DbSet<Kitap> Kitaplar => Set<Kitap>();
    public DbSet<Uye> Uyeler => Set<Uye>();
    public DbSet<Odunc> Oduncler => Set<Odunc>();
    public DbSet<Ceza> Cezalar => Set<Ceza>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Ayar> Ayarlar => Set<Ayar>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var simdi = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.OlusturmaTarihi = simdi;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.GuncellemeTarihi = simdi;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kitap>(entity =>
        {
            entity.Property(k => k.ISBN).HasMaxLength(32).IsRequired();
            entity.Property(k => k.Barkod).HasMaxLength(64);
            entity.Property(k => k.Ad).HasMaxLength(250).IsRequired();
            entity.Property(k => k.Yazar).HasMaxLength(200).IsRequired();
            entity.Property(k => k.YayinEvi).HasMaxLength(150);
            entity.Property(k => k.Kategori).HasMaxLength(100);
            entity.Property(k => k.Dil).HasMaxLength(50);
            entity.Property(k => k.RafKonumu).HasMaxLength(50);
            entity.Property(k => k.KapakYolu).HasMaxLength(500);
            entity.Property(k => k.Kaynak).HasMaxLength(150);

            entity.HasIndex(k => k.ISBN).IsUnique();
            entity.HasIndex(k => k.Barkod).IsUnique();
            entity.HasIndex(k => k.Ad);
        });

        modelBuilder.Entity<Uye>(entity =>
        {
            entity.Property(u => u.Ad).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Soyad).HasMaxLength(100).IsRequired();
            entity.Property(u => u.TcKimlik).HasMaxLength(11);
            entity.Property(u => u.OgrenciNo).HasMaxLength(30);
            entity.Property(u => u.Sinif).HasMaxLength(30);
            entity.Property(u => u.Birim).HasMaxLength(100);
            entity.Property(u => u.Telefon).HasMaxLength(20);
            entity.Property(u => u.Email).HasMaxLength(150);

            entity.HasIndex(u => u.TcKimlik).IsUnique();
            entity.HasIndex(u => u.OgrenciNo).IsUnique();
            entity.HasIndex(u => new { u.Ad, u.Soyad });
        });

        modelBuilder.Entity<Odunc>(entity =>
        {
            entity.HasOne(o => o.Kitap)
                .WithMany(k => k.Oduncler)
                .HasForeignKey(o => o.KitapId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Uye)
                .WithMany(u => u.Oduncler)
                .HasForeignKey(o => o.UyeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(o => o.Durum);
            entity.HasIndex(o => o.SonTeslimTarihi);
        });

        modelBuilder.Entity<Ceza>(entity =>
        {
            entity.Property(c => c.Tutar).HasPrecision(10, 2);

            entity.HasOne(c => c.Uye)
                .WithMany(u => u.Cezalar)
                .HasForeignKey(c => c.UyeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Odunc)
                .WithOne(o => o.Ceza)
                .HasForeignKey<Ceza>(c => c.OduncId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Rezervasyon>(entity =>
        {
            entity.HasOne(r => r.Kitap)
                .WithMany()
                .HasForeignKey(r => r.KitapId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Uye)
                .WithMany()
                .HasForeignKey(r => r.UyeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.Durum);
        });

        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.Property(k => k.KullaniciAdi).HasMaxLength(60).IsRequired();
            entity.Property(k => k.ParolaHash).HasMaxLength(256).IsRequired();
            entity.Property(k => k.ParolaSalt).HasMaxLength(256).IsRequired();
            entity.Property(k => k.AdSoyad).HasMaxLength(150).IsRequired();

            entity.HasIndex(k => k.KullaniciAdi).IsUnique();
        });

        modelBuilder.Entity<Ayar>(entity =>
        {
            entity.Property(a => a.Anahtar).HasMaxLength(100).IsRequired();
            entity.Property(a => a.Deger).HasMaxLength(500).IsRequired();
            entity.HasIndex(a => a.Anahtar).IsUnique();

            var baslangicTarihi = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            entity.HasData(
                new Ayar { Id = 1, Anahtar = "OduncSuresiGun", Deger = "14", Aciklama = "Varsayılan ödünç verme süresi (gün)", OlusturmaTarihi = baslangicTarihi, AktifMi = true },
                new Ayar { Id = 2, Anahtar = "MaksimumKitapSayisi", Deger = "3", Aciklama = "Bir üyenin aynı anda alabileceği en fazla kitap sayısı", OlusturmaTarihi = baslangicTarihi, AktifMi = true },
                new Ayar { Id = 3, Anahtar = "GunlukCezaTutari", Deger = "5", Aciklama = "Geciken her gün için uygulanacak ceza tutarı (TL)", OlusturmaTarihi = baslangicTarihi, AktifMi = true },
                new Ayar { Id = 4, Anahtar = "MaksimumUzatmaSayisi", Deger = "2", Aciklama = "Bir ödünç kaydının en fazla kaç kez uzatılabileceği", OlusturmaTarihi = baslangicTarihi, AktifMi = true },
                new Ayar { Id = 5, Anahtar = "Tema", Deger = "Light", Aciklama = "Uygulama arayüz teması (Light / Dark)", OlusturmaTarihi = baslangicTarihi, AktifMi = true }
            );
        });
    }
}
