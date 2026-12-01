namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Gecikme veya hasar kaynaklı üye ceza kaydını temsil eder.
/// </summary>
public class Ceza : BaseEntity
{
    public int UyeId { get; set; }
    public int? OduncId { get; set; }
    public decimal Tutar { get; set; }
    public int GecikmeGunu { get; set; }
    public string? Aciklama { get; set; }
    public bool OdendiMi { get; set; }
    public DateTime? OdemeTarihi { get; set; }

    public Uye Uye { get; set; } = null!;
    public Odunc? Odunc { get; set; }
}
