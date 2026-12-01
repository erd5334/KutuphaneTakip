using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using KutuphaneTakip.Services.Implementations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Tests.Services;

public class AuthAndCatalogServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly KutuphaneDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly AuthService _authService;
    private readonly KitapService _kitapService;
    private readonly UyeService _uyeService;

    public AuthAndCatalogServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<KutuphaneDbContext>().UseSqlite(_connection).Options;
        _context = new KutuphaneDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context);

        _authService = new AuthService(_unitOfWork);
        _kitapService = new KitapService(_unitOfWork);
        _uyeService = new UyeService(_unitOfWork);
    }

    [Fact]
    public async Task VarsayilanAdmin_OlusturulmaliVeGirisBasariliOlmali()
    {
        await _authService.VarsayilanAdminOlusturAsync();

        var basarili = await _authService.GirisYapAsync("admin", "Admin123!");
        Assert.True(basarili.Basarili);
        Assert.NotNull(basarili.Veri);
        Assert.Equal(KullaniciRol.Admin, basarili.Veri.Rol);

        var hatali = await _authService.GirisYapAsync("admin", "YanlisParola");
        Assert.False(hatali.Basarili);
    }

    [Fact]
    public async Task BeniHatirla_TokenIleOtomatikGirisVeCikisCalismali()
    {
        await _authService.VarsayilanAdminOlusturAsync();
        var giris = await _authService.GirisYapAsync("admin", "Admin123!");
        Assert.True(giris.Basarili);

        var tempSession = Path.Combine(Path.GetTempPath(), $"kt_session_{Guid.NewGuid()}.json");
        try
        {
            await _authService.OturumuHatirlaAsync(giris.Veri!.Id, tempSession);
            Assert.True(File.Exists(tempSession));

            var oto = await _authService.TokenIleGirisYapAsync(tempSession);
            Assert.True(oto.Basarili);
            Assert.Equal("admin", oto.Veri!.KullaniciAdi);

            await _authService.OturumuUnutAsync(tempSession);
            Assert.False(File.Exists(tempSession));

            var cikisSonrasi = await _authService.TokenIleGirisYapAsync(tempSession);
            Assert.False(cikisSonrasi.Basarili);
        }
        finally
        {
            if (File.Exists(tempSession)) File.Delete(tempSession);
        }
    }

    [Fact]
    public async Task KitapEkleme_MukerrerIsbnEngellenmeli()
    {
        var ilk = await _kitapService.EkleAsync(new Kitap { ISBN = "9789750719387", Ad = "Kitap 1", Yazar = "Yazar 1" });
        Assert.True(ilk.Basarili);

        var ikinci = await _kitapService.EkleAsync(new Kitap { ISBN = "9789750719387", Ad = "Kitap 2", Yazar = "Yazar 2" });
        Assert.False(ikinci.Basarili);
    }

    [Fact]
    public async Task KitapEkleme_BarkodBosIseOtomatikUretilmeli()
    {
        var sonuc = await _kitapService.EkleAsync(new Kitap { ISBN = "9786051592138", Ad = "Kelile ve Dimne", Yazar = "Neslihan Beyhan" });
        Assert.True(sonuc.Basarili);
        Assert.NotNull(sonuc.Veri);
        Assert.StartsWith("KT-", sonuc.Veri.Barkod);
    }

    [Fact]
    public async Task UyeEkleme_OgrenciIcinOgrenciNoZorunlu_GenelUyeIcinOpsiyonelOlmali()
    {
        var hataliOgrenci = await _uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.Ogrenci, Ad = "Ali", Soyad = "Veli" });
        Assert.False(hataliOgrenci.Basarili);

        var gecerliGenelUye = await _uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Zeynep", Soyad = "Kaya" });
        Assert.True(gecerliGenelUye.Basarili);
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
        _connection.Dispose();
    }
}
