namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Tüm veritabanı varlıkları için ortak temel sınıf (Soft Delete ve zaman damgaları dahil).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? GuncellemeTarihi { get; set; }
    public bool AktifMi { get; set; } = true;
}
