using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class KitapService : IKitapService
{
    private readonly IUnitOfWork _unitOfWork;

    public KitapService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<Kitap>> AraAsync(string? aramaMetni = null, string? kategori = null, CancellationToken cancellationToken = default)
        => _unitOfWork.Kitaplar.SearchAsync(aramaMetni, kategori, cancellationToken);

    public Task<Kitap?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _unitOfWork.Kitaplar.GetByIdAsync(id, cancellationToken);

    public Task<Kitap?> GetByIsbnOrBarkodAsync(string kod, CancellationToken cancellationToken = default)
        => _unitOfWork.Kitaplar.GetByIsbnOrBarkodAsync(kod, cancellationToken);

    public async Task<ServiceResult<Kitap>> EkleAsync(Kitap kitap, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kitap.ISBN) || string.IsNullOrWhiteSpace(kitap.Ad) || string.IsNullOrWhiteSpace(kitap.Yazar))
        {
            return ServiceResult<Kitap>.Hata("ISBN, Kitap Adı ve Yazar alanları zorunludur.");
        }

        kitap.ISBN = kitap.ISBN.Trim();
        kitap.Barkod = string.IsNullOrWhiteSpace(kitap.Barkod) ? null : kitap.Barkod.Trim();
        kitap.Ad = MetinDuzenleyici.BaslikDuzenle(kitap.Ad);
        kitap.Yazar = MetinDuzenleyici.BaslikDuzenle(kitap.Yazar);
        kitap.YayinEvi = MetinDuzenleyici.OpsiyonelBaslikDuzenle(kitap.YayinEvi);
        kitap.Kategori = MetinDuzenleyici.OpsiyonelBaslikDuzenle(kitap.Kategori);

        if (await _unitOfWork.Kitaplar.AnyAsync(k => k.ISBN == kitap.ISBN, cancellationToken))
        {
            return ServiceResult<Kitap>.Hata("Bu ISBN numarası ile kayıtlı bir kitap zaten var.");
        }

        if (kitap.Barkod is not null && await _unitOfWork.Kitaplar.AnyAsync(k => k.Barkod == kitap.Barkod, cancellationToken))
        {
            return ServiceResult<Kitap>.Hata("Bu barkod numarası başka bir kitaba atanmış.");
        }

        if (kitap.ToplamKopya < 1)
        {
            kitap.ToplamKopya = 1;
        }

        kitap.MevcutKopya = Math.Clamp(kitap.MevcutKopya, 0, kitap.ToplamKopya);
        if (kitap.MevcutKopya == 0 && kitap.Durum == KitapDurum.Musait)
        {
            kitap.MevcutKopya = kitap.ToplamKopya;
        }

        await _unitOfWork.Kitaplar.AddAsync(kitap, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(kitap.Barkod))
        {
            kitap.Barkod = $"KT-{kitap.Id:D6}";
            _unitOfWork.Kitaplar.Update(kitap);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<Kitap>.Ok(kitap, $"'{kitap.Ad}' kataloğa eklendi (Barkod: {kitap.Barkod}).");
    }

    public async Task<ServiceResult<Kitap>> GuncelleAsync(Kitap kitap, CancellationToken cancellationToken = default)
    {
        var mevcut = await _unitOfWork.Kitaplar.GetByIdAsync(kitap.Id, cancellationToken);
        if (mevcut is null)
        {
            return ServiceResult<Kitap>.Hata("Güncellenecek kitap bulunamadı.");
        }

        if (string.IsNullOrWhiteSpace(kitap.ISBN) || string.IsNullOrWhiteSpace(kitap.Ad) || string.IsNullOrWhiteSpace(kitap.Yazar))
        {
            return ServiceResult<Kitap>.Hata("ISBN, Kitap Adı ve Yazar alanları zorunludur.");
        }

        var yeniIsbn = kitap.ISBN.Trim();
        if (await _unitOfWork.Kitaplar.AnyAsync(k => k.Id != kitap.Id && k.ISBN == yeniIsbn, cancellationToken))
        {
            return ServiceResult<Kitap>.Hata("Bu ISBN başka bir kitapta kullanılıyor.");
        }

        var yeniBarkod = string.IsNullOrWhiteSpace(kitap.Barkod) ? null : kitap.Barkod.Trim();
        if (yeniBarkod is not null && await _unitOfWork.Kitaplar.AnyAsync(k => k.Id != kitap.Id && k.Barkod == yeniBarkod, cancellationToken))
        {
            return ServiceResult<Kitap>.Hata("Bu barkod başka bir kitapta kullanılıyor.");
        }

        mevcut.ISBN = yeniIsbn;
        mevcut.Barkod = yeniBarkod;
        mevcut.Ad = MetinDuzenleyici.BaslikDuzenle(kitap.Ad);
        mevcut.Yazar = MetinDuzenleyici.BaslikDuzenle(kitap.Yazar);
        mevcut.YayinEvi = MetinDuzenleyici.OpsiyonelBaslikDuzenle(kitap.YayinEvi);
        mevcut.BasimYili = kitap.BasimYili;
        mevcut.SayfaSayisi = kitap.SayfaSayisi;
        mevcut.Kategori = MetinDuzenleyici.OpsiyonelBaslikDuzenle(kitap.Kategori);
        mevcut.Dil = kitap.Dil?.Trim();
        mevcut.RafKonumu = kitap.RafKonumu?.Trim();
        mevcut.Aciklama = kitap.Aciklama?.Trim();
        mevcut.KapakYolu = kitap.KapakYolu;
        mevcut.ToplamKopya = Math.Max(1, kitap.ToplamKopya);
        mevcut.MevcutKopya = Math.Clamp(kitap.MevcutKopya, 0, mevcut.ToplamKopya);
        mevcut.Durum = kitap.Durum;

        _unitOfWork.Kitaplar.Update(mevcut);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Kitap>.Ok(mevcut, $"'{mevcut.Ad}' güncellendi.");
    }

    public async Task<ServiceResult> SilAsync(int id, CancellationToken cancellationToken = default)
    {
        var mevcut = await _unitOfWork.Kitaplar.GetByIdAsync(id, cancellationToken);
        if (mevcut is null)
        {
            return ServiceResult.Hata("Kitap bulunamadı.");
        }

        var aktifOduncVarMi = await _unitOfWork.Oduncler
            .AnyAsync(o => o.KitapId == id && o.IadeTarihi == null, cancellationToken);

        if (aktifOduncVarMi)
        {
            return ServiceResult.Hata("Üzerinde aktif ödünç kaydı bulunan kitap silinemez.");
        }

        _unitOfWork.Kitaplar.SoftDelete(mevcut);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok($"'{mevcut.Ad}' arşivlendi.");
    }

    public async Task<ServiceResult> KaliciSilAsync(int id, CancellationToken cancellationToken = default)
    {
        var mevcut = await _unitOfWork.Kitaplar.GetByIdAsync(id, cancellationToken);
        if (mevcut is null)
        {
            return ServiceResult.Hata("Kitap bulunamadı.");
        }

        var oduncGecmisiVarMi = await _unitOfWork.Oduncler.AnyAsync(o => o.KitapId == id, cancellationToken);
        if (oduncGecmisiVarMi)
        {
            return ServiceResult.Hata("Ödünç geçmişi bulunan kitap kalıcı olarak silinemez; bunun yerine 'Arşivle' kullanın.");
        }

        var rezVarMi = await _unitOfWork.Rezervasyonlar.AnyAsync(r => r.KitapId == id, cancellationToken);
        if (rezVarMi)
        {
            return ServiceResult.Hata("Rezervasyon kaydı bulunan kitap kalıcı olarak silinemez.");
        }

        _unitOfWork.Kitaplar.HardDelete(mevcut);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok($"'{mevcut.Ad}' veritabanından kalıcı olarak silindi.");
    }
}
