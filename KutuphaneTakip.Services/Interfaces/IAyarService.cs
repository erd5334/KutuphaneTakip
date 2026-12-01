using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public interface IAyarService
{
    Task<IReadOnlyList<Ayar>> TumAyarlariGetirAsync(CancellationToken cancellationToken = default);
    Task<string> DegerGetirAsync(string anahtar, string varsayilan = "", CancellationToken cancellationToken = default);
    Task<int> IntDegerGetirAsync(string anahtar, int varsayilan, CancellationToken cancellationToken = default);
    Task<decimal> DecimalDegerGetirAsync(string anahtar, decimal varsayilan, CancellationToken cancellationToken = default);
    Task<ServiceResult> AyarGuncelleAsync(string anahtar, string deger, string? aciklama = null, CancellationToken cancellationToken = default);
}
