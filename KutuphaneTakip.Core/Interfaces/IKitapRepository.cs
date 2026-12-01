using KutuphaneTakip.Core.Entities;

namespace KutuphaneTakip.Core.Interfaces;

/// <summary>
/// Kitaplara özel arama ve stok sorguları için repository sözleşmesi.
/// </summary>
public interface IKitapRepository : IRepository<Kitap>
{
    Task<Kitap?> GetByIsbnOrBarkodAsync(string kod, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Kitap>> SearchAsync(string? aramaMetni, string? kategori = null, CancellationToken cancellationToken = default);
}
