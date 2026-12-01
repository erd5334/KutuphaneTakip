using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KutuphaneTakip.Data.Context;

/// <summary>
/// EF Core tasarım zamanı (dotnet ef migrations) için DbContext fabrikası.
/// </summary>
public class KutuphaneDbContextFactory : IDesignTimeDbContextFactory<KutuphaneDbContext>
{
    public KutuphaneDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<KutuphaneDbContext>();
        optionsBuilder.UseSqlite("Data Source=kutuphane_design.db");
        return new KutuphaneDbContext(optionsBuilder.Options);
    }
}
