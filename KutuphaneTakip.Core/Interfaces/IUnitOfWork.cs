using KutuphaneTakip.Core.Entities;

namespace KutuphaneTakip.Core.Interfaces;

/// <summary>
/// Veritabanı işlemlerini tek bir transaction kapsamında koordine eder.
/// </summary>
public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    IKitapRepository Kitaplar { get; }
    IUyeRepository Uyeler { get; }
    IOduncRepository Oduncler { get; }
    IRepository<Ceza> Cezalar { get; }
    IRepository<Rezervasyon> Rezervasyonlar { get; }
    IRepository<Kullanici> Kullanicilar { get; }
    IRepository<Ayar> Ayarlar { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
