using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using KutuphaneTakip.Services.Implementations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Tests.Services;

public class OduncServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly KutuphaneDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly AyarService _ayarService;
    private readonly OduncService _oduncService;

    public OduncServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<KutuphaneDbContext>().UseSqlite(_connection).Options;
        _context = new KutuphaneDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context);

        _ayarService = new AyarService(_unitOfWork);
        _oduncService = new OduncService(_unitOfWork, _ayarService);
    }

    [Fact]
    public async Task OduncVerVeIadeAl_StokGuncellenmeli()
    {
        var kitap = new Kitap { ISBN = "9781111111111", Ad = "Sefiller", Yazar = "Victor Hugo", ToplamKopya = 1, MevcutKopya = 1 };
        var uye = new Uye { UyeTipi = UyeTipi.Ogretmen, Ad = "Mehmet", Soyad = "Ak" };
        await _unitOfWork.Kitaplar.AddAsync(kitap);
        await _unitOfWork.Uyeler.AddAsync(uye);
        await _unitOfWork.SaveChangesAsync();

        var oduncSonuc = await _oduncService.OduncVerAsync(kitap.Id, uye.Id);
        Assert.True(oduncSonuc.Basarili);
        Assert.Equal(0, kitap.MevcutKopya);
        Assert.Equal(KitapDurum.Oduncte, kitap.Durum);

        // Stok bittiği için ikinci üye alamamalı
        var uye2 = new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Elif", Soyad = "Su" };
        await _unitOfWork.Uyeler.AddAsync(uye2);
        await _unitOfWork.SaveChangesAsync();

        var stokDisi = await _oduncService.OduncVerAsync(kitap.Id, uye2.Id);
        Assert.False(stokDisi.Basarili);

        // İade sonrası stok 1'e dönmeli
        var iadeSonuc = await _oduncService.IadeAlAsync(oduncSonuc.Veri!.Id);
        Assert.True(iadeSonuc.Basarili);
        Assert.Equal(1, kitap.MevcutKopya);
        Assert.Equal(KitapDurum.Musait, kitap.Durum);
    }

    [Fact]
    public async Task GecikmeliIade_OtomatikCezaOlusturmaliVeOdemeSonrasiOduncAcilmali()
    {
        var kitap = new Kitap { ISBN = "9782222222222", Ad = "Suç ve Ceza", Yazar = "Dostoyevski", ToplamKopya = 2, MevcutKopya = 1 };
        var uye = new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Can", Soyad = "Yücel" };
        await _unitOfWork.Kitaplar.AddAsync(kitap);
        await _unitOfWork.Uyeler.AddAsync(uye);
        await _unitOfWork.SaveChangesAsync();

        var gecikmisOdunc = new Odunc
        {
            KitapId = kitap.Id,
            UyeId = uye.Id,
            VerilisTarihi = DateTime.UtcNow.AddDays(-20),
            SonTeslimTarihi = DateTime.UtcNow.AddDays(-3),
            Durum = OduncDurum.Aktif
        };
        await _unitOfWork.Oduncler.AddAsync(gecikmisOdunc);
        await _unitOfWork.SaveChangesAsync();

        var iadeSonuc = await _oduncService.IadeAlAsync(gecikmisOdunc.Id);
        Assert.True(iadeSonuc.Basarili);

        var cezalar = await _oduncService.OdenmemisCezalariGetirAsync(uye.Id);
        Assert.Single(cezalar);
        Assert.Equal(15m, cezalar[0].Tutar); // 3 gün * 5 TL varsayılan

        // Ödenmemiş ceza varken yeni kitap verilememeli
        var engellenen = await _oduncService.OduncVerAsync(kitap.Id, uye.Id);
        Assert.False(engellenen.Basarili);

        // Ceza ödenince yeni ödünç açılmalı
        var odeme = await _oduncService.CezaOdeAsync(cezalar[0].Id);
        Assert.True(odeme.Basarili);

        var yeniOdunc = await _oduncService.OduncVerAsync(kitap.Id, uye.Id);
        Assert.True(yeniOdunc.Basarili);
    }

    [Fact]
    public async Task SureUzatma_MaksimumSiniraUlasincaDurmali()
    {
        var kitap = new Kitap { ISBN = "9783333333333", Ad = "1984", Yazar = "George Orwell", ToplamKopya = 1, MevcutKopya = 1 };
        var uye = new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Deniz", Soyad = "Ay" };
        await _unitOfWork.Kitaplar.AddAsync(kitap);
        await _unitOfWork.Uyeler.AddAsync(uye);
        await _unitOfWork.SaveChangesAsync();

        var odunc = await _oduncService.OduncVerAsync(kitap.Id, uye.Id);
        Assert.True((await _oduncService.SureUzatAsync(odunc.Veri!.Id)).Basarili);
        Assert.True((await _oduncService.SureUzatAsync(odunc.Veri!.Id)).Basarili);

        // Varsayılan maks uzatma 2 -> 3. deneme reddedilmeli
        var ucuncu = await _oduncService.SureUzatAsync(odunc.Veri!.Id);
        Assert.False(ucuncu.Basarili);
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
        _connection.Dispose();
    }
}
