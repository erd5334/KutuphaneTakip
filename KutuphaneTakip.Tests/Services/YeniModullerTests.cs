using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using KutuphaneTakip.Services.Implementations;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.Services.Parsers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Tests.Services;

public class YeniModullerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly KutuphaneDbContext _context;
    private readonly UnitOfWork _unitOfWork;

    public YeniModullerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<KutuphaneDbContext>().UseSqlite(_connection).Options;
        _context = new KutuphaneDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context);
    }

    [Fact]
    public void KimlikMrz_Td1MetnindenTcAdSoyadCozmeli()
    {
        var mrz = """
                  I<TURA12B34567<12345678901<<<<
                  9001012M3001015TUR<<<<<<<<<<<6
                  YILMAZ<<AHMET<MEHMET<<<<<<<<<<
                  """;

        var sonuc = KimlikMrzAyristirici.Ayristir(mrz);
        Assert.True(sonuc.Basarili);
        Assert.Equal("12345678901", sonuc.Veri!.TcKimlik);
        Assert.Equal("AHMET MEHMET", sonuc.Veri.Ad);
        Assert.Equal("YILMAZ", sonuc.Veri.Soyad);
    }

    [Fact]
    public void KimlikOnYuz_TurkceKarakterleriKoruyarakCozmeli()
    {
        var ocr = """
                  TÜRKİYE CUMHURİYETİ KİMLİK KARTI
                  T.C. Kimlik No / TR Identity No
                  12345678901
                  Soyadı / Surname
                  ERDOĞAN
                  Adı / Given Name(s)
                  İBRAHİM ŞÜKRÜ
                  """;

        var sonuc = KimlikOnYuzAyristirici.Ayristir(ocr);
        Assert.True(sonuc.Basarili);
        Assert.Equal("12345678901", sonuc.Veri!.TcKimlik);
        Assert.Equal("ERDOĞAN", sonuc.Veri.Soyad);
        Assert.Equal("İBRAHİM ŞÜKRÜ", sonuc.Veri.Ad);
    }

    [Fact]
    public void TurkceBaslikDuzeni_IlkHarfleriBuyutmalı()
    {
        Assert.Equal("Kelile Ve Dimne", KutuphaneTakip.Services.Common.MetinDuzenleyici.BaslikDuzenle("kelile ve dimne"));
        Assert.Equal("İbrahim Erdoğan", KutuphaneTakip.Services.Common.MetinDuzenleyici.BaslikDuzenle("İBRAHİM ERDOĞAN"));
        Assert.Equal("Işık Yılmaz", KutuphaneTakip.Services.Common.MetinDuzenleyici.BaslikDuzenle("ışık yılmaz"));
    }

    [Fact]
    public async Task Rezervasyon_IadeSonrasiHazirDurumunaGecmeli()
    {
        var kitapService = new KitapService(_unitOfWork);
        var uyeService = new UyeService(_unitOfWork);
        var ayarService = new AyarService(_unitOfWork);
        var oduncService = new OduncService(_unitOfWork, ayarService);
        var rezService = new RezervasyonService(_unitOfWork);

        var k = (await kitapService.EkleAsync(new Kitap { ISBN = "9780001112223", Ad = "Rezerve Kitap", Yazar = "Yazar", ToplamKopya = 1, MevcutKopya = 1 })).Veri!;
        var u1 = (await uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Birinci", Soyad = "Uye" })).Veri!;
        var u2 = (await uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Ikinci", Soyad = "Uye" })).Veri!;

        var odunc = (await oduncService.OduncVerAsync(k.Id, u1.Id)).Veri!;
        var rez = await rezService.OlusturAsync(k.Id, u2.Id);
        Assert.True(rez.Basarili);

        var iade = await oduncService.IadeAlAsync(odunc.Id);
        Assert.True(iade.Basarili);
        Assert.Contains("Ikinci Uye", iade.Mesaj);

        var aktifler = await rezService.AktifRezervasyonlariGetirAsync();
        Assert.Single(aktifler);
        Assert.Equal(RezervasyonDurum.Hazir, aktifler[0].Rezervasyon.Durum);
    }

    [Fact]
    public async Task BarkodEtiketiPdf_DosyaOlusturmali()
    {
        var kitapService = new KitapService(_unitOfWork);
        await kitapService.EkleAsync(new Kitap { ISBN = "9786051592138", Ad = "Kelile ve Dimne", Yazar = "Neslihan Beyhan", RafKonumu = "A-1" });

        var barkodServisi = new BarkodEtiketServisi(_unitOfWork);
        var pdfYolu = Path.Combine(Path.GetTempPath(), $"kt_etiket_{Guid.NewGuid()}.pdf");
        try
        {
            var sonuc = await barkodServisi.BarkodEtiketleriPdfOlusturAsync(pdfYolu);
            Assert.True(sonuc.Basarili);
            Assert.True(File.Exists(pdfYolu));
            Assert.True(new FileInfo(pdfYolu).Length > 1000);
        }
        finally
        {
            if (File.Exists(pdfYolu)) File.Delete(pdfYolu);
        }
    }

    [Fact]
    public async Task KitapKaliciSil_Ve_VeritabaniSifirlaCalismali()
    {
        var kitapService = new KitapService(_unitOfWork);
        var uyeService = new UyeService(_unitOfWork);
        var authService = new AuthService(_unitOfWork);
        await authService.VarsayilanAdminOlusturAsync();

        var k = (await kitapService.EkleAsync(new Kitap { ISBN = "9780009998887", Ad = "Silinecek Kitap", Yazar = "Yazar" })).Veri!;
        var kalici = await kitapService.KaliciSilAsync(k.Id);
        Assert.True(kalici.Basarili);
        Assert.Empty(await kitapService.AraAsync());

        await kitapService.EkleAsync(new Kitap { ISBN = "9780009998888", Ad = "Sıfırlanacak Kitap", Yazar = "Yazar" });
        await uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Test", Soyad = "Uye" });

        var yonetim = new VeritabaniYonetimService(_context);
        var sifirla = await yonetim.VeritabaniniSifirlaAsync(personelleriKoru: true);
        Assert.True(sifirla.Basarili);
        Assert.Empty(await kitapService.AraAsync());
        Assert.Empty(await uyeService.AraAsync());
        Assert.Single(await authService.TumKullanicilariGetirAsync());
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
        _connection.Dispose();
    }
}
