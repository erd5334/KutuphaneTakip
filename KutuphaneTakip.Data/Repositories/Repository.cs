using System.Linq.Expressions;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Data.Repositories;

/// <summary>
/// Tüm varlıklar için ortak EF Core repository implementasyonu.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly KutuphaneDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(KutuphaneDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(e => e.Id == id && e.AktifMi, cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(bool sadeceAktifler = true, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking();
        if (sadeceAktifler)
        {
            query = query.Where(e => e.AktifMi);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Where(e => e.AktifMi)
            .Where(predicate)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(e => e.AktifMi)
            .FirstOrDefaultAsync(predicate, cancellationToken);
    }

    public virtual async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(e => e.AktifMi)
            .AnyAsync(predicate, cancellationToken);
    }

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(e => e.AktifMi);
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query.CountAsync(cancellationToken);
    }

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(entity, cancellationToken);
    }

    public virtual async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
    {
        await DbSet.AddRangeAsync(entities, cancellationToken);
    }

    public virtual void Update(T entity)
    {
        DbSet.Update(entity);
    }

    public virtual void SoftDelete(T entity)
    {
        entity.AktifMi = false;
        entity.GuncellemeTarihi = DateTime.UtcNow;
        DbSet.Update(entity);
    }

    public virtual void HardDelete(T entity)
    {
        DbSet.Remove(entity);
    }
}
