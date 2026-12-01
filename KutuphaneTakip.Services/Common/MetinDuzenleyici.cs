using System.Globalization;

namespace KutuphaneTakip.Services.Common;

/// <summary>
/// Türkçe kültür kurallarına (i/İ, ı/I) uygun olarak her kelimenin ilk harfini büyük yapar.
/// </summary>
public static class MetinDuzenleyici
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static string BaslikDuzenle(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }

        var kucuk = TrCulture.TextInfo.ToLower(metin.Trim());
        return TrCulture.TextInfo.ToTitleCase(kucuk);
    }

    public static string? OpsiyonelBaslikDuzenle(string? metin)
    {
        return string.IsNullOrWhiteSpace(metin) ? null : BaslikDuzenle(metin);
    }
}
