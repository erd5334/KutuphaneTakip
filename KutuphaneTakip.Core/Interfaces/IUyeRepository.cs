using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Interfaces;

/// <summary>
/// Üyelere özel arama ve tip bazlı sorgular için repository sözleşmesi.
/// </summary>
public interface IUyeRepository : IRepository<Uye>
{
    Task<Uye?> GetByTcOrOgrenciNoAsync(string kod, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Uye>> SearchAsync(string? aramaMetni, UyeTipi? uyeTipi = null, CancellationToken cancellationToken = default);
}
