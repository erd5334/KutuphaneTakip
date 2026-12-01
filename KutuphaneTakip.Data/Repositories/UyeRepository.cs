using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Data.Repositories;

public class UyeRepository : Repository<Uye>, IUyeRepository
{
    public UyeRepository(KutuphaneDbContext context) : base(context)
    {
    }

    public async Task<Uye?> GetByTcOrOgrenciNoAsync(string kod, CancellationToken cancellationToken = default)
    {
        var temizKod = kod.Trim();
        return await DbSet
            .Where(u => u.AktifMi && (u.TcKimlik == temizKod || u.OgrenciNo == temizKod))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Uye>> SearchAsync(string? aramaMetni, UyeTipi? uyeTipi = null, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().Where(u => u.AktifMi);

        if (uyeTipi.HasValue)
        {
            query = query.Where(u => u.UyeTipi == uyeTipi.Value);
        }

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var aranan = aramaMetni.Trim().ToLower();
            query = query.Where(u =>
                u.Ad.ToLower().Contains(aranan) ||
                u.Soyad.ToLower().Contains(aranan) ||
                (u.TcKimlik != null && u.TcKimlik.Contains(aranan)) ||
                (u.OgrenciNo != null && u.OgrenciNo.ToLower().Contains(aranan)) ||
                (u.Sinif != null && u.Sinif.ToLower().Contains(aranan)));
        }

        return await query.OrderBy(u => u.Ad).ThenBy(u => u.Soyad).ToListAsync(cancellationToken);
    }
}
