using System.Globalization;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

public class AyarService : IAyarService
{
    private readonly IUnitOfWork _unitOfWork;

    public AyarService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<Ayar>> TumAyarlariGetirAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Ayarlar.GetAllAsync(true, cancellationToken);

    public async Task<string> DegerGetirAsync(string anahtar, string varsayilan = "", CancellationToken cancellationToken = default)
    {
        var ayar = await _unitOfWork.Ayarlar.FirstOrDefaultAsync(a => a.Anahtar == anahtar, cancellationToken);
        return ayar is null ? varsayilan : ayar.Deger;
    }

    public async Task<int> IntDegerGetirAsync(string anahtar, int varsayilan, CancellationToken cancellationToken = default)
    {
        var deger = await DegerGetirAsync(anahtar, string.Empty, cancellationToken);
        return int.TryParse(deger, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sonuc)
            ? sonuc
            : varsayilan;
    }

    public async Task<decimal> DecimalDegerGetirAsync(string anahtar, decimal varsayilan, CancellationToken cancellationToken = default)
    {
        var deger = await DegerGetirAsync(anahtar, string.Empty, cancellationToken);
        return decimal.TryParse(deger, NumberStyles.Number, CultureInfo.InvariantCulture, out var sonuc)
            ? sonuc
            : varsayilan;
    }

    public async Task<ServiceResult> AyarGuncelleAsync(string anahtar, string deger, string? aciklama = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            return ServiceResult.Hata("Ayar anahtarı boş olamaz.");
        }

        var mevcut = await _unitOfWork.Ayarlar.FirstOrDefaultAsync(a => a.Anahtar == anahtar.Trim(), cancellationToken);
        if (mevcut is null)
        {
            await _unitOfWork.Ayarlar.AddAsync(new Ayar
            {
                Anahtar = anahtar.Trim(),
                Deger = deger.Trim(),
                Aciklama = aciklama
            }, cancellationToken);
        }
        else
        {
            mevcut.Deger = deger.Trim();
            if (aciklama is not null)
            {
                mevcut.Aciklama = aciklama;
            }

            _unitOfWork.Ayarlar.Update(mevcut);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Ayar güncellendi.");
    }
}
