using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Data.Repositories;

public class KitapRepository : Repository<Kitap>, IKitapRepository
{
    public KitapRepository(KutuphaneDbContext context) : base(context)
    {
    }

    public async Task<Kitap?> GetByIsbnOrBarkodAsync(string kod, CancellationToken cancellationToken = default)
    {
        var temizKod = kod.Trim();
        return await DbSet
            .Where(k => k.AktifMi && (k.ISBN == temizKod || k.Barkod == temizKod))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Kitap>> SearchAsync(string? aramaMetni, string? kategori = null, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().Where(k => k.AktifMi);

        if (!string.IsNullOrWhiteSpace(kategori))
        {
            var kat = kategori.Trim();
            query = query.Where(k => k.Kategori == kat);
        }

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var aranan = aramaMetni.Trim().ToLower();
            query = query.Where(k =>
                k.Ad.ToLower().Contains(aranan) ||
                k.Yazar.ToLower().Contains(aranan) ||
                k.ISBN.ToLower().Contains(aranan) ||
                (k.Barkod != null && k.Barkod.ToLower().Contains(aranan)) ||
                (k.YayinEvi != null && k.YayinEvi.ToLower().Contains(aranan)));
        }

        return await query.OrderBy(k => k.Ad).ToListAsync(cancellationToken);
    }
}
