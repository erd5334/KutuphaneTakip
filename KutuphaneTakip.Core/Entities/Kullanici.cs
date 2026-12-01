using KutuphaneTakip.Core.Enums;

namespace KutuphaneTakip.Core.Entities;

/// <summary>
/// Uygulamaya giriş yapabilen yetkili personeli temsil eder. Parola yalnızca hash + salt olarak saklanır.
/// </summary>
public class Kullanici : BaseEntity
{
    public string KullaniciAdi { get; set; } = string.Empty;
    public string ParolaHash { get; set; } = string.Empty;
    public string ParolaSalt { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public KullaniciRol Rol { get; set; } = KullaniciRol.Gorevli;
    public DateTime? SonGirisTarihi { get; set; }
}
