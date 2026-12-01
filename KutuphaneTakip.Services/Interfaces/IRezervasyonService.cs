using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public record RezervasyonDetay(Rezervasyon Rezervasyon, string KitapAdi, string UyeAdi);

public interface IRezervasyonService
{
    Task<IReadOnlyList<RezervasyonDetay>> AktifRezervasyonlariGetirAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<Rezervasyon>> OlusturAsync(int kitapId, int uyeId, string? notlar = null, CancellationToken cancellationToken = default);
    Task<ServiceResult> IptalEtAsync(int rezervasyonId, CancellationToken cancellationToken = default);
    Task<ServiceResult> TamamlaAsync(int rezervasyonId, CancellationToken cancellationToken = default);
}
