using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class OduncService : IOduncService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAyarService _ayarService;

    public OduncService(IUnitOfWork unitOfWork, IAyarService ayarService)
    {
        _unitOfWork = unitOfWork;
        _ayarService = ayarService;
    }

    public Task<IReadOnlyList<Odunc>> AktifOduncleriGetirAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Oduncler.GetAktifOdunclerWithDetayAsync(cancellationToken);

    public Task<IReadOnlyList<Odunc>> GecikenleriGetirAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Oduncler.GetGecikenlerWithDetayAsync(DateTime.UtcNow, cancellationToken);

    public Task<IReadOnlyList<Odunc>> UyeGecmisiniGetirAsync(int uyeId, CancellationToken cancellationToken = default)
        => _unitOfWork.Oduncler.GetByUyeIdWithDetayAsync(uyeId, cancellationToken);

    public async Task<IReadOnlyList<Ceza>> OdenmemisCezalariGetirAsync(int? uyeId = null, CancellationToken cancellationToken = default)
    {
        if (uyeId.HasValue)
        {
            return await _unitOfWork.Cezalar.FindAsync(c => !c.OdendiMi && c.UyeId == uyeId.Value, cancellationToken);
        }

        return await _unitOfWork.Cezalar.FindAsync(c => !c.OdendiMi, cancellationToken);
    }

    public async Task<ServiceResult<Odunc>> OduncVerAsync(int kitapId, int uyeId, string? notlar = null, CancellationToken cancellationToken = default)
    {
        var kitap = await _unitOfWork.Kitaplar.GetByIdAsync(kitapId, cancellationToken);
        if (kitap is null)
        {
            return ServiceResult<Odunc>.Hata("Kitap bulunamadı.");
        }

        if (kitap.MevcutKopya <= 0 || kitap.Durum is KitapDurum.Bakimda or KitapDurum.Kayip)
        {
            return ServiceResult<Odunc>.Hata($"'{kitap.Ad}' şu anda ödünç verilmeye uygun değil.");
        }

        var uye = await _unitOfWork.Uyeler.GetByIdAsync(uyeId, cancellationToken);
        if (uye is null)
        {
            return ServiceResult<Odunc>.Hata("Üye bulunamadı.");
        }

        if (uye.UyelikBitisTarihi.HasValue && uye.UyelikBitisTarihi.Value.Date < DateTime.UtcNow.Date)
        {
            return ServiceResult<Odunc>.Hata($"'{uye.AdSoyad}' adlı üyenin üyelik süresi dolmuş.");
        }

        var odenmemisCeza = await _unitOfWork.Cezalar.AnyAsync(c => c.UyeId == uyeId && !c.OdendiMi, cancellationToken);
        if (odenmemisCeza)
        {
            return ServiceResult<Odunc>.Hata($"'{uye.AdSoyad}' adlı üyenin ödenmemiş cezası bulunduğu için yeni kitap verilemez.");
        }

        var ayniKitapAktif = await _unitOfWork.Oduncler
            .AnyAsync(o => o.UyeId == uyeId && o.KitapId == kitapId && o.IadeTarihi == null, cancellationToken);
        if (ayniKitapAktif)
        {
            return ServiceResult<Odunc>.Hata("Üyenin üzerinde bu kitabın zaten aktif bir kopyası var.");
        }

        var maksKitap = await _ayarService.IntDegerGetirAsync("MaksimumKitapSayisi", 3, cancellationToken);
        var aktifSayisi = await _unitOfWork.Oduncler.GetAktifOduncSayisiByUyeAsync(uyeId, cancellationToken);
        if (aktifSayisi >= maksKitap)
        {
            return ServiceResult<Odunc>.Hata($"Üye aynı anda en fazla {maksKitap} kitap ödünç alabilir.");
        }

        var oduncSuresiGun = await _ayarService.IntDegerGetirAsync("OduncSuresiGun", 14, cancellationToken);
        var simdi = DateTime.UtcNow;

        var odunc = new Odunc
        {
            KitapId = kitapId,
            UyeId = uyeId,
            VerilisTarihi = simdi,
            SonTeslimTarihi = simdi.AddDays(oduncSuresiGun),
            Durum = OduncDurum.Aktif,
            Notlar = notlar?.Trim()
        };

        kitap.MevcutKopya -= 1;
        kitap.Durum = kitap.MevcutKopya == 0 ? KitapDurum.Oduncte : KitapDurum.Musait;

        await _unitOfWork.Oduncler.AddAsync(odunc, cancellationToken);
        _unitOfWork.Kitaplar.Update(kitap);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Odunc>.Ok(odunc, $"'{kitap.Ad}' kitabı '{uye.AdSoyad}' adına ödünç verildi.");
    }

    public async Task<ServiceResult<Odunc>> IadeAlAsync(int oduncId, string? notlar = null, CancellationToken cancellationToken = default)
    {
        var odunc = await _unitOfWork.Oduncler.GetByIdAsync(oduncId, cancellationToken);
        if (odunc is null)
        {
            return ServiceResult<Odunc>.Hata("Ödünç kaydı bulunamadı.");
        }

        if (odunc.IadeTarihi.HasValue)
        {
            return ServiceResult<Odunc>.Hata("Bu kitap zaten iade edilmiş.");
        }

        var kitap = await _unitOfWork.Kitaplar.GetByIdAsync(odunc.KitapId, cancellationToken);
        if (kitap is null)
        {
            return ServiceResult<Odunc>.Hata("İlişkili kitap kaydı bulunamadı.");
        }

        var simdi = DateTime.UtcNow;
        odunc.IadeTarihi = simdi;
        odunc.Durum = OduncDurum.IadeEdildi;
        if (!string.IsNullOrWhiteSpace(notlar))
        {
            odunc.Notlar = string.IsNullOrWhiteSpace(odunc.Notlar)
                ? notlar.Trim()
                : $"{odunc.Notlar} | İade: {notlar.Trim()}";
        }

        kitap.MevcutKopya = Math.Min(kitap.ToplamKopya, kitap.MevcutKopya + 1);
        if (kitap.Durum == KitapDurum.Oduncte && kitap.MevcutKopya > 0)
        {
            kitap.Durum = KitapDurum.Musait;
        }

        var gecikmeMesaji = string.Empty;
        if (simdi.Date > odunc.SonTeslimTarihi.Date)
        {
            var gecikmeGunu = (simdi.Date - odunc.SonTeslimTarihi.Date).Days;
            var gunlukCeza = await _ayarService.DecimalDegerGetirAsync("GunlukCezaTutari", 5m, cancellationToken);
            var cezaTutari = gecikmeGunu * gunlukCeza;

            if (cezaTutari > 0)
            {
                var ceza = new Ceza
                {
                    UyeId = odunc.UyeId,
                    OduncId = odunc.Id,
                    GecikmeGunu = gecikmeGunu,
                    Tutar = cezaTutari,
                    Aciklama = $"{gecikmeGunu} gün gecikme cezası",
                    OdendiMi = false
                };
                await _unitOfWork.Cezalar.AddAsync(ceza, cancellationToken);
                gecikmeMesaji = $" ({gecikmeGunu} gün gecikme: {cezaTutari:N2} TL ceza oluşturuldu)";
            }
        }

        var rezervasyonMesaji = string.Empty;
        var bekleyenler = await _unitOfWork.Rezervasyonlar.FindAsync(
            r => r.KitapId == kitap.Id && r.Durum == RezervasyonDurum.Bekliyor,
            cancellationToken);
        var ilkBekleyen = bekleyenler.OrderBy(r => r.TalepTarihi).FirstOrDefault();
        if (ilkBekleyen is not null)
        {
            var takipKaydi = await _unitOfWork.Rezervasyonlar.GetByIdAsync(ilkBekleyen.Id, cancellationToken);
            if (takipKaydi is not null)
            {
                takipKaydi.Durum = RezervasyonDurum.Hazir;
                _unitOfWork.Rezervasyonlar.Update(takipKaydi);
                var bekleyenUye = await _unitOfWork.Uyeler.GetByIdAsync(takipKaydi.UyeId, cancellationToken);
                rezervasyonMesaji = bekleyenUye is not null
                    ? $" | Rezervasyon: {bekleyenUye.AdSoyad} bekliyor!"
                    : " | Rezervasyon: Sırada bekleyen üye var!";
            }
        }

        _unitOfWork.Oduncler.Update(odunc);
        _unitOfWork.Kitaplar.Update(kitap);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Odunc>.Ok(odunc, $"'{kitap.Ad}' iade alındı{gecikmeMesaji}{rezervasyonMesaji}.");
    }

    public async Task<ServiceResult<Odunc>> SureUzatAsync(int oduncId, CancellationToken cancellationToken = default)
    {
        var odunc = await _unitOfWork.Oduncler.GetByIdAsync(oduncId, cancellationToken);
        if (odunc is null)
        {
            return ServiceResult<Odunc>.Hata("Ödünç kaydı bulunamadı.");
        }

        if (odunc.IadeTarihi.HasValue)
        {
            return ServiceResult<Odunc>.Hata("İade edilmiş kitabın süresi uzatılamaz.");
        }

        var maksUzatma = await _ayarService.IntDegerGetirAsync("MaksimumUzatmaSayisi", 2, cancellationToken);
        if (odunc.UzatmaSayisi >= maksUzatma)
        {
            return ServiceResult<Odunc>.Hata($"En fazla {maksUzatma} kez süre uzatılabilir.");
        }

        var ekGun = await _ayarService.IntDegerGetirAsync("OduncSuresiGun", 14, cancellationToken);
        odunc.SonTeslimTarihi = odunc.SonTeslimTarihi.AddDays(ekGun);
        odunc.UzatmaSayisi += 1;

        _unitOfWork.Oduncler.Update(odunc);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Odunc>.Ok(odunc, $"Teslim tarihi {odunc.SonTeslimTarihi:dd.MM.yyyy} tarihine uzatıldı.");
    }

    public async Task<ServiceResult> CezaOdeAsync(int cezaId, CancellationToken cancellationToken = default)
    {
        var ceza = await _unitOfWork.Cezalar.GetByIdAsync(cezaId, cancellationToken);
        if (ceza is null)
        {
            return ServiceResult.Hata("Ceza kaydı bulunamadı.");
        }

        if (ceza.OdendiMi)
        {
            return ServiceResult.Hata("Bu ceza zaten ödenmiş.");
        }

        ceza.OdendiMi = true;
        ceza.OdemeTarihi = DateTime.UtcNow;
        _unitOfWork.Cezalar.Update(ceza);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok($"{ceza.Tutar:N2} TL ceza tahsil edildi.");
    }
}
