using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class UyeService : IUyeService
{
    private readonly IUnitOfWork _unitOfWork;

    public UyeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<Uye>> AraAsync(string? aramaMetni = null, UyeTipi? uyeTipi = null, CancellationToken cancellationToken = default)
        => _unitOfWork.Uyeler.SearchAsync(aramaMetni, uyeTipi, cancellationToken);

    public Task<Uye?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _unitOfWork.Uyeler.GetByIdAsync(id, cancellationToken);

    public Task<Uye?> GetByTcOrOgrenciNoAsync(string kod, CancellationToken cancellationToken = default)
        => _unitOfWork.Uyeler.GetByTcOrOgrenciNoAsync(kod, cancellationToken);

    public async Task<ServiceResult<Uye>> EkleAsync(Uye uye, CancellationToken cancellationToken = default)
    {
        var dogrulama = TemelDogrulama(uye);
        if (!dogrulama.Basarili)
        {
            return ServiceResult<Uye>.Hata(dogrulama.Mesaj);
        }

        if (uye.TcKimlik is not null && await _unitOfWork.Uyeler.AnyAsync(u => u.TcKimlik == uye.TcKimlik, cancellationToken))
        {
            return ServiceResult<Uye>.Hata("Bu T.C. Kimlik numarası ile kayıtlı bir üye zaten var.");
        }

        if (uye.OgrenciNo is not null && await _unitOfWork.Uyeler.AnyAsync(u => u.OgrenciNo == uye.OgrenciNo, cancellationToken))
        {
            return ServiceResult<Uye>.Hata("Bu öğrenci numarası başka bir üyeye atanmış.");
        }

        await _unitOfWork.Uyeler.AddAsync(uye, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Uye>.Ok(uye, $"'{uye.AdSoyad}' üye olarak eklendi.");
    }

    public async Task<ServiceResult<Uye>> GuncelleAsync(Uye uye, CancellationToken cancellationToken = default)
    {
        var mevcut = await _unitOfWork.Uyeler.GetByIdAsync(uye.Id, cancellationToken);
        if (mevcut is null)
        {
            return ServiceResult<Uye>.Hata("Güncellenecek üye bulunamadı.");
        }

        var dogrulama = TemelDogrulama(uye);
        if (!dogrulama.Basarili)
        {
            return ServiceResult<Uye>.Hata(dogrulama.Mesaj);
        }

        if (uye.TcKimlik is not null && await _unitOfWork.Uyeler.AnyAsync(u => u.Id != uye.Id && u.TcKimlik == uye.TcKimlik, cancellationToken))
        {
            return ServiceResult<Uye>.Hata("Bu T.C. Kimlik numarası başka bir üyede kayıtlı.");
        }

        if (uye.OgrenciNo is not null && await _unitOfWork.Uyeler.AnyAsync(u => u.Id != uye.Id && u.OgrenciNo == uye.OgrenciNo, cancellationToken))
        {
            return ServiceResult<Uye>.Hata("Bu öğrenci numarası başka bir üyede kayıtlı.");
        }

        mevcut.UyeTipi = uye.UyeTipi;
        mevcut.Ad = uye.Ad;
        mevcut.Soyad = uye.Soyad;
        mevcut.TcKimlik = uye.TcKimlik;
        mevcut.OgrenciNo = uye.OgrenciNo;
        mevcut.Sinif = uye.Sinif;
        mevcut.Birim = uye.Birim;
        mevcut.Telefon = uye.Telefon;
        mevcut.Email = uye.Email;
        mevcut.Adres = uye.Adres;
        mevcut.UyelikBitisTarihi = uye.UyelikBitisTarihi;
        mevcut.Notlar = uye.Notlar;

        _unitOfWork.Uyeler.Update(mevcut);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Uye>.Ok(mevcut, $"'{mevcut.AdSoyad}' güncellendi.");
    }

    public async Task<ServiceResult> SilAsync(int id, CancellationToken cancellationToken = default)
    {
        var mevcut = await _unitOfWork.Uyeler.GetByIdAsync(id, cancellationToken);
        if (mevcut is null)
        {
            return ServiceResult.Hata("Üye bulunamadı.");
        }

        var aktifOduncVarMi = await _unitOfWork.Oduncler.GetAktifOduncSayisiByUyeAsync(id, cancellationToken) > 0;
        if (aktifOduncVarMi)
        {
            return ServiceResult.Hata("Üzerinde iade edilmemiş kitap bulunan üye silinemez.");
        }

        var odenmemisCezaVarMi = await _unitOfWork.Cezalar.AnyAsync(c => c.UyeId == id && !c.OdendiMi, cancellationToken);
        if (odenmemisCezaVarMi)
        {
            return ServiceResult.Hata("Ödenmemiş cezası bulunan üye silinemez.");
        }

        _unitOfWork.Uyeler.SoftDelete(mevcut);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok($"'{mevcut.AdSoyad}' arşivlendi.");
    }

    private static ServiceResult TemelDogrulama(Uye uye)
    {
        if (string.IsNullOrWhiteSpace(uye.Ad) || string.IsNullOrWhiteSpace(uye.Soyad))
        {
            return ServiceResult.Hata("Ad ve Soyad alanları zorunludur.");
        }

        uye.Ad = MetinDuzenleyici.BaslikDuzenle(uye.Ad);
        uye.Soyad = MetinDuzenleyici.BaslikDuzenle(uye.Soyad);
        uye.TcKimlik = string.IsNullOrWhiteSpace(uye.TcKimlik) ? null : uye.TcKimlik.Trim();
        uye.OgrenciNo = string.IsNullOrWhiteSpace(uye.OgrenciNo) ? null : uye.OgrenciNo.Trim();
        uye.Sinif = string.IsNullOrWhiteSpace(uye.Sinif) ? null : uye.Sinif.Trim();
        uye.Birim = string.IsNullOrWhiteSpace(uye.Birim) ? null : uye.Birim.Trim();
        uye.Telefon = string.IsNullOrWhiteSpace(uye.Telefon) ? null : uye.Telefon.Trim();
        uye.Email = string.IsNullOrWhiteSpace(uye.Email) ? null : uye.Email.Trim();

        if (uye.TcKimlik is not null && (uye.TcKimlik.Length != 11 || !uye.TcKimlik.All(char.IsDigit)))
        {
            return ServiceResult.Hata("T.C. Kimlik numarası 11 haneli rakamlardan oluşmalıdır.");
        }

        if (uye.UyeTipi == UyeTipi.Ogrenci && string.IsNullOrWhiteSpace(uye.OgrenciNo))
        {
            return ServiceResult.Hata("Öğrenci tipi üyeler için Öğrenci Numarası zorunludur.");
        }

        return ServiceResult.Ok();
    }
}
