using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Tests.Data;

public class UnitOfWorkTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly KutuphaneDbContext _context;
    private readonly UnitOfWork _unitOfWork;

    public UnitOfWorkTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<KutuphaneDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new KutuphaneDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context);
    }

    [Fact]
    public async Task VarsayilanAyarlar_SeedVerisiOlusturulmali()
    {
        var ayarlar = await _unitOfWork.Ayarlar.GetAllAsync();
        Assert.Equal(5, ayarlar.Count);
        Assert.Contains(ayarlar, a => a.Anahtar == "OduncSuresiGun" && a.Deger == "14");
    }

    [Fact]
    public async Task KitapVeUyeEkleme_AramaVeSoftDeleteCalismali()
    {
        var kitap = new Kitap
        {
            ISBN = "9789750719387",
            Barkod = "BRK-001",
            Ad = "Kürk Mantolu Madonna",
            Yazar = "Sabahattin Ali",
            ToplamKopya = 3,
            MevcutKopya = 3
        };

        var uye = new Uye
        {
            UyeTipi = UyeTipi.Ogrenci,
            Ad = "Ahmet",
            Soyad = "Yılmaz",
            OgrenciNo = "1042",
            Sinif = "10-A"
        };

        await _unitOfWork.Kitaplar.AddAsync(kitap);
        await _unitOfWork.Uyeler.AddAsync(uye);
        await _unitOfWork.SaveChangesAsync();

        var bulunanKitap = await _unitOfWork.Kitaplar.GetByIsbnOrBarkodAsync("BRK-001");
        Assert.NotNull(bulunanKitap);
        Assert.Equal("Kürk Mantolu Madonna", bulunanKitap.Ad);

        var bulunanUyeler = await _unitOfWork.Uyeler.SearchAsync("1042", UyeTipi.Ogrenci);
        Assert.Single(bulunanUyeler);

        _unitOfWork.Kitaplar.SoftDelete(bulunanKitap);
        await _unitOfWork.SaveChangesAsync();

        var aktifKitaplar = await _unitOfWork.Kitaplar.GetAllAsync(sadeceAktifler: true);
        Assert.Empty(aktifKitaplar);

        var tumKitaplar = await _unitOfWork.Kitaplar.GetAllAsync(sadeceAktifler: false);
        Assert.Single(tumKitaplar);
    }

    [Fact]
    public async Task OduncKaydi_AktifVeGecikenSorgulariCalismali()
    {
        var kitap = new Kitap { ISBN = "9780000000001", Ad = "Test Kitabı", Yazar = "Yazar" };
        var uye = new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Ayşe", Soyad = "Demir" };

        await _unitOfWork.Kitaplar.AddAsync(kitap);
        await _unitOfWork.Uyeler.AddAsync(uye);
        await _unitOfWork.SaveChangesAsync();

        var gecikenOdunc = new Odunc
        {
            KitapId = kitap.Id,
            UyeId = uye.Id,
            VerilisTarihi = DateTime.UtcNow.AddDays(-20),
            SonTeslimTarihi = DateTime.UtcNow.AddDays(-6),
            Durum = OduncDurum.Aktif
        };

        await _unitOfWork.Oduncler.AddAsync(gecikenOdunc);
        await _unitOfWork.SaveChangesAsync();

        var aktifSayisi = await _unitOfWork.Oduncler.GetAktifOduncSayisiByUyeAsync(uye.Id);
        Assert.Equal(1, aktifSayisi);

        var gecikenler = await _unitOfWork.Oduncler.GetGecikenlerWithDetayAsync(DateTime.UtcNow);
        Assert.Single(gecikenler);
        Assert.Equal("Test Kitabı", gecikenler[0].Kitap.Ad);
        Assert.Equal("Ayşe Demir", gecikenler[0].Uye.AdSoyad);
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
        _connection.Dispose();
    }
}
