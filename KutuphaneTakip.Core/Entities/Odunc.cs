using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Bir üyenin bir kitabı ödünç alma ve iade etme kaydını temsil eder.
/// </summary>
public class Odunc : BaseEntity
{
    public int KitapId { get; set; }
    public int UyeId { get; set; }
    public DateTime VerilisTarihi { get; set; } = DateTime.UtcNow;
    public DateTime SonTeslimTarihi { get; set; }
    public DateTime? IadeTarihi { get; set; }
    public int UzatmaSayisi { get; set; }
    public OduncDurum Durum { get; set; } = OduncDurum.Aktif;
    public string? Notlar { get; set; }

    public Kitap Kitap { get; set; } = null!;
    public Uye Uye { get; set; } = null!;
    public Ceza? Ceza { get; set; }
}
