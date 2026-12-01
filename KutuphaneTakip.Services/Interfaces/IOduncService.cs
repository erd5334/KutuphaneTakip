using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public interface IOduncService
{
    Task<IReadOnlyList<Odunc>> AktifOduncleriGetirAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Odunc>> GecikenleriGetirAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Odunc>> UyeGecmisiniGetirAsync(int uyeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Ceza>> OdenmemisCezalariGetirAsync(int? uyeId = null, CancellationToken cancellationToken = default);

    Task<ServiceResult<Odunc>> OduncVerAsync(int kitapId, int uyeId, string? notlar = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<Odunc>> IadeAlAsync(int oduncId, string? notlar = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<Odunc>> SureUzatAsync(int oduncId, CancellationToken cancellationToken = default);
    Task<ServiceResult> CezaOdeAsync(int cezaId, CancellationToken cancellationToken = default);
}
