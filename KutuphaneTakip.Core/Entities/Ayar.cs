namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Uygulama iş kurallarını ve tercihlerini dinamik olarak saklayan anahtar-değer ayarı.
/// </summary>
public class Ayar : BaseEntity
{
    public string Anahtar { get; set; } = string.Empty;
    public string Deger { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
}
