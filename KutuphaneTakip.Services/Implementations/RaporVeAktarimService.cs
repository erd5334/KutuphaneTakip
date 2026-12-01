using ClosedXML.Excel;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class RaporVeAktarimService : IRaporVeAktarimService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKitapService _kitapService;
    private readonly IUyeService _uyeService;

    public RaporVeAktarimService(IUnitOfWork unitOfWork, IKitapService kitapService, IUyeService uyeService)
    {
        _unitOfWork = unitOfWork;
        _kitapService = kitapService;
        _uyeService = uyeService;
    }

    public async Task<RaporOzeti> RaporOzetiGetirAsync(CancellationToken cancellationToken = default)
    {
        var tumOduncler = await _unitOfWork.Oduncler.GetAllAsync(true, cancellationToken);
        var aktifler = await _unitOfWork.Oduncler.GetAktifOdunclerWithDetayAsync(cancellationToken);
        var gecikenler = await _unitOfWork.Oduncler.GetGecikenlerWithDetayAsync(DateTime.UtcNow, cancellationToken);
        var cezalar = await _unitOfWork.Cezalar.FindAsync(c => !c.OdendiMi, cancellationToken);
        var kitaplar = (await _unitOfWork.Kitaplar.GetAllAsync(true, cancellationToken)).ToDictionary(k => k.Id);
        var uyeler = (await _unitOfWork.Uyeler.GetAllAsync(true, cancellationToken)).ToDictionary(u => u.Id);

        var enCokOkunanlar = tumOduncler
            .GroupBy(o => o.KitapId)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g =>
            {
                kitaplar.TryGetValue(g.Key, out var k);
                return new PopulerKitapOzet(k?.Ad ?? $"Kitap #{g.Key}", k?.Yazar ?? "-", g.Count());
            })
            .ToList();

        var enAktifUyeler = tumOduncler
            .GroupBy(o => o.UyeId)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g =>
            {
                uyeler.TryGetValue(g.Key, out var u);
                return new AktifUyeOzet(u?.AdSoyad ?? $"Üye #{g.Key}", u?.UyeTipi.ToString() ?? "-", g.Count());
            })
            .ToList();

        return new RaporOzeti(
            tumOduncler.Count,
            aktifler.Count,
            gecikenler.Count,
            cezalar.Sum(c => c.Tutar),
            enCokOkunanlar,
            enAktifUyeler);
    }

    public async Task<ServiceResult<int>> KitaplarExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        var kitaplar = await _unitOfWork.Kitaplar.GetAllAsync(true, cancellationToken);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Kitaplar");
        var basliklar = new[] { "ISBN", "Barkod", "Ad", "Yazar", "YayınEvi", "BasımYılı", "SayfaSayısı", "Kategori", "RafKonumu", "ToplamKopya", "MevcutKopya", "Durum" };
        for (var i = 0; i < basliklar.Length; i++)
        {
            ws.Cell(1, i + 1).Value = basliklar[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
        }

        var satir = 2;
        foreach (var k in kitaplar)
        {
            ws.Cell(satir, 1).Value = k.ISBN;
            ws.Cell(satir, 2).Value = k.Barkod ?? string.Empty;
            ws.Cell(satir, 3).Value = k.Ad;
            ws.Cell(satir, 4).Value = k.Yazar;
            ws.Cell(satir, 5).Value = k.YayinEvi ?? string.Empty;
            ws.Cell(satir, 6).Value = k.BasimYili?.ToString() ?? string.Empty;
            ws.Cell(satir, 7).Value = k.SayfaSayisi?.ToString() ?? string.Empty;
            ws.Cell(satir, 8).Value = k.Kategori ?? string.Empty;
            ws.Cell(satir, 9).Value = k.RafKonumu ?? string.Empty;
            ws.Cell(satir, 10).Value = k.ToplamKopya;
            ws.Cell(satir, 11).Value = k.MevcutKopya;
            ws.Cell(satir, 12).Value = k.Durum.ToString();
            satir++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(dosyaYolu);
        return ServiceResult<int>.Ok(kitaplar.Count, $"{kitaplar.Count} kitap Excel'e aktarıldı.");
    }

    public async Task<ServiceResult<int>> UyelerExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        var uyeler = await _unitOfWork.Uyeler.GetAllAsync(true, cancellationToken);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Uyeler");
        var basliklar = new[] { "ÜyeTipi", "Ad", "Soyad", "TcKimlik", "ÖğrenciNo", "Sınıf", "Birim", "Telefon", "Email" };
        for (var i = 0; i < basliklar.Length; i++)
        {
            ws.Cell(1, i + 1).Value = basliklar[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
        }

        var satir = 2;
        foreach (var u in uyeler)
        {
            ws.Cell(satir, 1).Value = u.UyeTipi.ToString();
            ws.Cell(satir, 2).Value = u.Ad;
            ws.Cell(satir, 3).Value = u.Soyad;
            ws.Cell(satir, 4).Value = u.TcKimlik ?? string.Empty;
            ws.Cell(satir, 5).Value = u.OgrenciNo ?? string.Empty;
            ws.Cell(satir, 6).Value = u.Sinif ?? string.Empty;
            ws.Cell(satir, 7).Value = u.Birim ?? string.Empty;
            ws.Cell(satir, 8).Value = u.Telefon ?? string.Empty;
            ws.Cell(satir, 9).Value = u.Email ?? string.Empty;
            satir++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(dosyaYolu);
        return ServiceResult<int>.Ok(uyeler.Count, $"{uyeler.Count} üye Excel'e aktarıldı.");
    }

    public async Task<ServiceResult<int>> GecikenlerExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        var gecikenler = await _unitOfWork.Oduncler.GetGecikenlerWithDetayAsync(DateTime.UtcNow, cancellationToken);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Gecikenler");
        var basliklar = new[] { "Kitap", "ISBN", "Üye", "ÜyeTipi", "Telefon", "VerilişTarihi", "SonTeslimTarihi", "GecikmeGünü" };
        for (var i = 0; i < basliklar.Length; i++)
        {
            ws.Cell(1, i + 1).Value = basliklar[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
        }

        var satir = 2;
        foreach (var o in gecikenler)
        {
            ws.Cell(satir, 1).Value = o.Kitap.Ad;
            ws.Cell(satir, 2).Value = o.Kitap.ISBN;
            ws.Cell(satir, 3).Value = o.Uye.AdSoyad;
            ws.Cell(satir, 4).Value = o.Uye.UyeTipi.ToString();
            ws.Cell(satir, 5).Value = o.Uye.Telefon ?? string.Empty;
            ws.Cell(satir, 6).Value = o.VerilisTarihi.ToLocalTime().ToString("dd.MM.yyyy");
            ws.Cell(satir, 7).Value = o.SonTeslimTarihi.ToLocalTime().ToString("dd.MM.yyyy");
            ws.Cell(satir, 8).Value = Math.Max(0, (DateTime.UtcNow.Date - o.SonTeslimTarihi.Date).Days);
            satir++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(dosyaYolu);
        return ServiceResult<int>.Ok(gecikenler.Count, $"{gecikenler.Count} gecikmiş kayıt Excel'e aktarıldı.");
    }

    public async Task<ServiceResult<AktarimOzeti>> KitaplarExcelIceAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(dosyaYolu))
        {
            return ServiceResult<AktarimOzeti>.Hata("Seçilen Excel dosyası bulunamadı.");
        }

        using var wb = new XLWorkbook(dosyaYolu);
        var ws = wb.Worksheets.First();
        var eklenen = 0;
        var atlanan = 0;

        foreach (var row in ws.RowsUsed().Skip(1))
        {
            var isbn = row.Cell(1).GetString().Trim();
            var barkod = row.Cell(2).GetString().Trim();
            var ad = row.Cell(3).GetString().Trim();
            var yazar = row.Cell(4).GetString().Trim();

            if (string.IsNullOrWhiteSpace(isbn) || string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(yazar))
            {
                atlanan++;
                continue;
            }

            var kitap = new Kitap
            {
                ISBN = isbn,
                Barkod = string.IsNullOrWhiteSpace(barkod) ? null : barkod,
                Ad = ad,
                Yazar = yazar,
                YayinEvi = row.Cell(5).GetString().Trim(),
                BasimYili = int.TryParse(row.Cell(6).GetString(), out var yil) ? yil : null,
                SayfaSayisi = int.TryParse(row.Cell(7).GetString(), out var sayfa) ? sayfa : null,
                Kategori = row.Cell(8).GetString().Trim(),
                RafKonumu = row.Cell(9).GetString().Trim(),
                ToplamKopya = int.TryParse(row.Cell(10).GetString(), out var kopya) && kopya > 0 ? kopya : 1,
                MevcutKopya = int.TryParse(row.Cell(10).GetString(), out var kopya2) && kopya2 > 0 ? kopya2 : 1,
                Kaynak = "Excel İçe Aktarım"
            };

            var sonuc = await _kitapService.EkleAsync(kitap, cancellationToken);
            if (sonuc.Basarili)
            {
                eklenen++;
            }
            else
            {
                atlanan++;
            }
        }

        var ozet = new AktarimOzeti(eklenen, atlanan);
        return ServiceResult<AktarimOzeti>.Ok(ozet, $"Excel içe aktarım tamamlandı: {eklenen} eklendi, {atlanan} atlandı.");
    }

    public async Task<ServiceResult<AktarimOzeti>> UyelerExcelIceAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(dosyaYolu))
        {
            return ServiceResult<AktarimOzeti>.Hata("Seçilen Excel dosyası bulunamadı.");
        }

        using var wb = new XLWorkbook(dosyaYolu);
        var ws = wb.Worksheets.First();
        var eklenen = 0;
        var atlanan = 0;

        foreach (var row in ws.RowsUsed().Skip(1))
        {
            var tipStr = row.Cell(1).GetString().Trim();
            var ad = row.Cell(2).GetString().Trim();
            var soyad = row.Cell(3).GetString().Trim();

            if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad))
            {
                atlanan++;
                continue;
            }

            var tip = Enum.TryParse<UyeTipi>(tipStr, true, out var parsedTip) ? parsedTip : UyeTipi.Ogrenci;
            var uye = new Uye
            {
                UyeTipi = tip,
                Ad = ad,
                Soyad = soyad,
                TcKimlik = row.Cell(4).GetString().Trim(),
                OgrenciNo = row.Cell(5).GetString().Trim(),
                Sinif = row.Cell(6).GetString().Trim(),
                Birim = row.Cell(7).GetString().Trim(),
                Telefon = row.Cell(8).GetString().Trim(),
                Email = row.Cell(9).GetString().Trim()
            };

            var sonuc = await _uyeService.EkleAsync(uye, cancellationToken);
            if (sonuc.Basarili)
            {
                eklenen++;
            }
            else
            {
                atlanan++;
            }
        }

        var ozet = new AktarimOzeti(eklenen, atlanan);
        return ServiceResult<AktarimOzeti>.Ok(ozet, $"Excel içe aktarım tamamlandı: {eklenen} eklendi, {atlanan} atlandı.");
    }
}
