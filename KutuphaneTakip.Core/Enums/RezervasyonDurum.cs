namespace KutuphaneTakip.Core.Enums;

/// <summary>
/// Kitap rezervasyon (sıra bekleme) durumlarını belirtir.
/// </summary>
public enum RezervasyonDurum
{
    Bekliyor = 1,
    Hazir = 2,
    Tamamlandi = 3,
    Iptal = 4
}
