using System;

namespace KutuphaneTakip.UI.Services;

/// <summary>
/// Tüm ViewModel'lerin sağ alt Toast bildirimleri göndermesini sağlayan olay yöneticisi.
/// </summary>
public class BildirimYoneticisi
{
    public event Action<string, bool>? BildirimGeldi;

    public void Goster(string mesaj, bool basarili = true)
    {
        BildirimGeldi?.Invoke(mesaj, basarili);
    }
}
