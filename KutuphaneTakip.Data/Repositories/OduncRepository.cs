using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Data.Repositories;

public class OduncRepository : Repository<Odunc>, IOduncRepository
{
    public OduncRepository(KutuphaneDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Odunc>> GetAktifOdunclerWithDetayAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(o => o.Kitap)
            .Include(o => o.Uye)
            .Where(o => o.AktifMi && (o.Durum == OduncDurum.Aktif || o.Durum == OduncDurum.Gecikmis))
            .OrderBy(o => o.SonTeslimTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Odunc>> GetGecikenlerWithDetayAsync(DateTime referansTarih, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(o => o.Kitap)
            .Include(o => o.Uye)
            .Where(o => o.AktifMi && o.IadeTarihi == null && o.SonTeslimTarihi < referansTarih)
            .OrderBy(o => o.SonTeslimTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Odunc>> GetByUyeIdWithDetayAsync(int uyeId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(o => o.Kitap)
            .Include(o => o.Ceza)
            .Where(o => o.AktifMi && o.UyeId == uyeId)
            .OrderByDescending(o => o.VerilisTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetAktifOduncSayisiByUyeAsync(int uyeId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .CountAsync(o => o.AktifMi && o.UyeId == uyeId && o.IadeTarihi == null, cancellationToken);
    }
}
