using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using KutuphaneTakip.Services.Implementations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Tests.Services;

public class RaporVeAktarimServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly KutuphaneDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly KitapService _kitapService;
    private readonly UyeService _uyeService;
    private readonly RaporVeAktarimService _raporService;

    public RaporVeAktarimServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<KutuphaneDbContext>().UseSqlite(_connection).Options;
        _context = new KutuphaneDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context);

        _kitapService = new KitapService(_unitOfWork);
        _uyeService = new UyeService(_unitOfWork);
        _raporService = new RaporVeAktarimService(_unitOfWork, _kitapService, _uyeService);
    }

    [Fact]
    public async Task ExcelDisaVeIceAktarim_KitapVeUyeDongusuCalismali()
    {
        await _kitapService.EkleAsync(new Kitap { ISBN = "9786051592138", Ad = "Kelile ve Dimne", Yazar = "Neslihan Beyhan", ToplamKopya = 2, MevcutKopya = 2 });
        await _uyeService.EkleAsync(new Uye { UyeTipi = UyeTipi.Ogrenci, Ad = "Ece", Soyad = "Demir", OgrenciNo = "2024", Sinif = "8-B" });

        var kitapExcel = Path.Combine(Path.GetTempPath(), $"kt_kitap_{Guid.NewGuid()}.xlsx");
        var uyeExcel = Path.Combine(Path.GetTempPath(), $"kt_uye_{Guid.NewGuid()}.xlsx");

        try
        {
            var kitapDisa = await _raporService.KitaplarExcelDisaAktarAsync(kitapExcel);
            Assert.True(kitapDisa.Basarili);
            Assert.Equal(1, kitapDisa.Veri);
            Assert.True(File.Exists(kitapExcel));

            var uyeDisa = await _raporService.UyelerExcelDisaAktarAsync(uyeExcel);
            Assert.True(uyeDisa.Basarili);
            Assert.Equal(1, uyeDisa.Veri);

            // Aynı Excel'i tekrar içe aktar -> mükerrer olduğu için 0 eklenmeli, 1 atlanmalı
            var kitapIce = await _raporService.KitaplarExcelIceAktarAsync(kitapExcel);
            Assert.True(kitapIce.Basarili);
            Assert.Equal(0, kitapIce.Veri!.EklenenSayisi);
            Assert.Equal(1, kitapIce.Veri!.AtlananSayisi);
        }
        finally
        {
            if (File.Exists(kitapExcel)) File.Delete(kitapExcel);
            if (File.Exists(uyeExcel)) File.Delete(uyeExcel);
        }
    }

    [Fact]
    public async Task RaporOzeti_EnCokOkunanVeAktifUyeHesaplanmali()
    {
        var k = new Kitap { ISBN = "9789750719387", Ad = "Kürk Mantolu Madonna", Yazar = "Sabahattin Ali", ToplamKopya = 3, MevcutKopya = 3 };
        var u = new Uye { UyeTipi = UyeTipi.GenelUye, Ad = "Murat", Soyad = "Kaya" };
        await _kitapService.EkleAsync(k);
        await _uyeService.EkleAsync(u);

        var ayarService = new AyarService(_unitOfWork);
        var oduncService = new OduncService(_unitOfWork, ayarService);
        await oduncService.OduncVerAsync(k.Id, u.Id);

        var ozet = await _raporService.RaporOzetiGetirAsync();
        Assert.Equal(1, ozet.ToplamOduncSayisi);
        Assert.Equal(1, ozet.AktifOduncSayisi);
        Assert.Single(ozet.EnCokOkunanKitaplar);
        Assert.Equal("Kürk Mantolu Madonna", ozet.EnCokOkunanKitaplar[0].KitapAdi);
        Assert.Single(ozet.EnAktifUyeler);
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
        _connection.Dispose();
    }
}
