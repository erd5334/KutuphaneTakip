using KutuphaneTakip.Core.Entities;

namespace KutuphaneTakip.Core.Interfaces;

/// <summary>
/// Ödünç kayıtları ve gecikme sorguları için repository sözleşmesi.
/// </summary>
public interface IOduncRepository : IRepository<Odunc>
{
    Task<IReadOnlyList<Odunc>> GetAktifOdunclerWithDetayAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Odunc>> GetGecikenlerWithDetayAsync(DateTime referansTarih, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Odunc>> GetByUyeIdWithDetayAsync(int uyeId, CancellationToken cancellationToken = default);
    Task<int> GetAktifOduncSayisiByUyeAsync(int uyeId, CancellationToken cancellationToken = default);
}
