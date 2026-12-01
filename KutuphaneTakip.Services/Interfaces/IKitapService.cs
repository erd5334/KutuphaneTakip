using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public interface IKitapService
{
    Task<IReadOnlyList<Kitap>> AraAsync(string? aramaMetni = null, string? kategori = null, CancellationToken cancellationToken = default);
    Task<Kitap?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Kitap?> GetByIsbnOrBarkodAsync(string kod, CancellationToken cancellationToken = default);
    Task<ServiceResult<Kitap>> EkleAsync(Kitap kitap, CancellationToken cancellationToken = default);
    Task<ServiceResult<Kitap>> GuncelleAsync(Kitap kitap, CancellationToken cancellationToken = default);
    Task<ServiceResult> SilAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult> KaliciSilAsync(int id, CancellationToken cancellationToken = default);
}
