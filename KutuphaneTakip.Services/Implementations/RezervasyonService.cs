using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class RezervasyonService : IRezervasyonService
{
    private readonly IUnitOfWork _unitOfWork;

    public RezervasyonService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<RezervasyonDetay>> AktifRezervasyonlariGetirAsync(CancellationToken cancellationToken = default)
    {
        var kayitlar = await _unitOfWork.Rezervasyonlar.FindAsync(
            r => r.Durum == RezervasyonDurum.Bekliyor || r.Durum == RezervasyonDurum.Hazir,
            cancellationToken);

        var kitaplar = (await _unitOfWork.Kitaplar.GetAllAsync(true, cancellationToken)).ToDictionary(k => k.Id);
        var uyeler = (await _unitOfWork.Uyeler.GetAllAsync(true, cancellationToken)).ToDictionary(u => u.Id);

        return kayitlar
            .OrderBy(r => r.TalepTarihi)
            .Select(r =>
            {
                kitaplar.TryGetValue(r.KitapId, out var k);
                uyeler.TryGetValue(r.UyeId, out var u);
                return new RezervasyonDetay(r, k?.Ad ?? $"Kitap #{r.KitapId}", u?.AdSoyad ?? $"Üye #{r.UyeId}");
            })
            .ToList();
    }

    public async Task<ServiceResult<Rezervasyon>> OlusturAsync(int kitapId, int uyeId, string? notlar = null, CancellationToken cancellationToken = default)
    {
        var kitap = await _unitOfWork.Kitaplar.GetByIdAsync(kitapId, cancellationToken);
        if (kitap is null)
        {
            return ServiceResult<Rezervasyon>.Hata("Kitap bulunamadı.");
        }

        if (kitap.MevcutKopya > 0)
        {
            return ServiceResult<Rezervasyon>.Hata($"'{kitap.Ad}' şu anda müsait ({kitap.MevcutKopya} kopya); rezervasyon yerine doğrudan ödünç verebilirsiniz.");
        }

        var uye = await _unitOfWork.Uyeler.GetByIdAsync(uyeId, cancellationToken);
        if (uye is null)
        {
            return ServiceResult<Rezervasyon>.Hata("Üye bulunamadı.");
        }

        var zatenVar = await _unitOfWork.Rezervasyonlar.AnyAsync(
            r => r.KitapId == kitapId && r.UyeId == uyeId &&
                 (r.Durum == RezervasyonDurum.Bekliyor || r.Durum == RezervasyonDurum.Hazir),
            cancellationToken);

        if (zatenVar)
        {
            return ServiceResult<Rezervasyon>.Hata("Bu üye için bu kitapta zaten aktif bir rezervasyon var.");
        }

        var rezervasyon = new Rezervasyon
        {
            KitapId = kitapId,
            UyeId = uyeId,
            TalepTarihi = DateTime.UtcNow,
            Durum = RezervasyonDurum.Bekliyor,
            Notlar = notlar?.Trim()
        };

        await _unitOfWork.Rezervasyonlar.AddAsync(rezervasyon, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Rezervasyon>.Ok(rezervasyon, $"'{kitap.Ad}' için '{uye.AdSoyad}' sıraya eklendi.");
    }

    public async Task<ServiceResult> IptalEtAsync(int rezervasyonId, CancellationToken cancellationToken = default)
    {
        var kayit = await _unitOfWork.Rezervasyonlar.GetByIdAsync(rezervasyonId, cancellationToken);
        if (kayit is null)
        {
            return ServiceResult.Hata("Rezervasyon kaydı bulunamadı.");
        }

        kayit.Durum = RezervasyonDurum.Iptal;
        _unitOfWork.Rezervasyonlar.Update(kayit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Rezervasyon iptal edildi.");
    }

    public async Task<ServiceResult> TamamlaAsync(int rezervasyonId, CancellationToken cancellationToken = default)
    {
        var kayit = await _unitOfWork.Rezervasyonlar.GetByIdAsync(rezervasyonId, cancellationToken);
        if (kayit is null)
        {
            return ServiceResult.Hata("Rezervasyon kaydı bulunamadı.");
        }

        kayit.Durum = RezervasyonDurum.Tamamlandi;
        _unitOfWork.Rezervasyonlar.Update(kayit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Rezervasyon tamamlandı.");
    }
}
