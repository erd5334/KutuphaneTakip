using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public interface IUyeService
{
    Task<IReadOnlyList<Uye>> AraAsync(string? aramaMetni = null, UyeTipi? uyeTipi = null, CancellationToken cancellationToken = default);
    Task<Uye?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Uye?> GetByTcOrOgrenciNoAsync(string kod, CancellationToken cancellationToken = default);
    Task<ServiceResult<Uye>> EkleAsync(Uye uye, CancellationToken cancellationToken = default);
    Task<ServiceResult<Uye>> GuncelleAsync(Uye uye, CancellationToken cancellationToken = default);
    Task<ServiceResult> SilAsync(int id, CancellationToken cancellationToken = default);
}
