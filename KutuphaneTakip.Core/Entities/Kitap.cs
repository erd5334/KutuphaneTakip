using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Kütüphane kataloğundaki bir kitap kaydını ve kopya stok bilgisini temsil eder.
/// </summary>
public class Kitap : BaseEntity
{
    public string ISBN { get; set; } = string.Empty;
    public string? Barkod { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Yazar { get; set; } = string.Empty;
    public string? YayinEvi { get; set; }
    public int? BasimYili { get; set; }
    public int? SayfaSayisi { get; set; }
    public string? Kategori { get; set; }
    public string? Dil { get; set; }
    public string? RafKonumu { get; set; }
    public string? Aciklama { get; set; }
    public string? KapakYolu { get; set; }
    public string? Kaynak { get; set; }
    public int ToplamKopya { get; set; } = 1;
    public int MevcutKopya { get; set; } = 1;
    public KitapDurum Durum { get; set; } = KitapDurum.Musait;

    public ICollection<Odunc> Oduncler { get; set; } = new List<Odunc>();
}
