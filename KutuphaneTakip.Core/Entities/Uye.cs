using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Okul veya genel kütüphane üyesini temsil eder.
/// </summary>
public class Uye : BaseEntity
{
    public UyeTipi UyeTipi { get; set; } = UyeTipi.Ogrenci;
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string? TcKimlik { get; set; }
    public string? OgrenciNo { get; set; }
    public string? Sinif { get; set; }
    public string? Birim { get; set; }
    public string? Telefon { get; set; }
    public string? Email { get; set; }
    public string? Adres { get; set; }
    public DateTime KayitTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? UyelikBitisTarihi { get; set; }
    public string? Notlar { get; set; }

    public ICollection<Odunc> Oduncler { get; set; } = new List<Odunc>();
    public ICollection<Ceza> Cezalar { get; set; } = new List<Ceza>();

    public string AdSoyad => $"{Ad} {Soyad}".Trim();
}
