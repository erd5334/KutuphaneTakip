using System.Text.RegularExpressions;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Parsers;

public record KimlikMrzBilgisi(string TcKimlik, string Ad, string Soyad);

/// <summary>
/// Yeni T.C. Kimlik Kartlarının arkasındaki 3 satırlık TD1 MRZ metninden
/// T.C. Kimlik No, Ad ve Soyad bilgilerini yerel olarak ayrıştırır.
/// </summary>
public static partial class KimlikMrzAyristirici
{
    public static ServiceResult<KimlikMrzBilgisi> Ayristir(string? hamMetin)
    {
        if (string.IsNullOrWhiteSpace(hamMetin))
        {
            return ServiceResult<KimlikMrzBilgisi>.Hata("MRZ metni boş olamaz.");
        }

        var satirlar = hamMetin
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var birlesik = string.Join("", satirlar).ToUpperInvariant();

        // 11 haneli T.C. Kimlik No yakala (1-9 ile başlayan 11 rakam)
        var tcMatch = TcRegex().Match(satirlar.Length > 0 ? satirlar[0] : birlesik);
        if (!tcMatch.Success)
        {
            tcMatch = TcRegex().Match(birlesik);
        }

        if (!tcMatch.Success)
        {
            return ServiceResult<KimlikMrzBilgisi>.Hata("MRZ içinde 11 haneli T.C. Kimlik Numarası bulunamadı.");
        }

        var tc = tcMatch.Value;
        var ad = string.Empty;
        var soyad = string.Empty;

        // 3. satır (harfle başlayan ve << içeren isim satırı): SOYAD<<AD<IKINCI_AD<<<<
        var isimSatiri = satirlar.LastOrDefault(s => s.Contains("<<") && s.Length > 0 && char.IsLetter(s[0]))
                         ?? satirlar.LastOrDefault(s => s.Contains("<<"))
                         ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(isimSatiri))
        {
            var bolumler = isimSatiri.Split("<<", 2, StringSplitOptions.None);
            soyad = TemizleIsim(bolumler[0]);
            if (bolumler.Length > 1)
            {
                ad = TemizleIsim(bolumler[1]);
            }
        }

        return ServiceResult<KimlikMrzBilgisi>.Ok(
            new KimlikMrzBilgisi(tc, ad, soyad),
            string.IsNullOrWhiteSpace(ad)
                ? "T.C. Kimlik Numarası okundu."
                : $"Kimlik okundu: {ad} {soyad} ({tc})");
    }

    private static string TemizleIsim(string parca)
    {
        return parca.Replace('<', ' ').Trim();
    }

    [GeneratedRegex(@"[1-9]\d{10}")]
    private static partial Regex TcRegex();
}
