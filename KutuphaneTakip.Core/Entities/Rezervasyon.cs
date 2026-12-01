using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Tüm kopyaları ödünçte olan bir kitap için üyenin sıra bekleme kaydını temsil eder.
/// </summary>
public class Rezervasyon : BaseEntity
{
    public int KitapId { get; set; }
    public int UyeId { get; set; }
    public DateTime TalepTarihi { get; set; } = DateTime.UtcNow;
    public RezervasyonDurum Durum { get; set; } = RezervasyonDurum.Bekliyor;
    public string? Notlar { get; set; }

    public Kitap Kitap { get; set; } = null!;
    public Uye Uye { get; set; } = null!;
}
