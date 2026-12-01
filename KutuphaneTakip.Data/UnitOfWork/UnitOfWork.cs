using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.Repositories;

namespace KutuphaneTakip.Data.UnitOfWork;

/// <summary>
/// Tüm repository'leri tek bir DbContext yaşam döngüsünde yönetir.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly KutuphaneDbContext _context;

    public UnitOfWork(KutuphaneDbContext context)
    {
        _context = context;
        Kitaplar = new KitapRepository(context);
        Uyeler = new UyeRepository(context);
        Oduncler = new OduncRepository(context);
        Cezalar = new Repository<Ceza>(context);
        Rezervasyonlar = new Repository<Rezervasyon>(context);
        Kullanicilar = new Repository<Kullanici>(context);
        Ayarlar = new Repository<Ayar>(context);
    }

    public IKitapRepository Kitaplar { get; }
    public IUyeRepository Uyeler { get; }
    public IOduncRepository Oduncler { get; }
    public IRepository<Ceza> Cezalar { get; }
    public IRepository<Rezervasyon> Rezervasyonlar { get; }
    public IRepository<Kullanici> Kullanicilar { get; }
    public IRepository<Ayar> Ayarlar { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _context.DisposeAsync();
    }
}
