using System.Text.RegularExpressions;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Parsers;

/// <summary>
/// Yeni T.C. Kimlik Kartlarının ön yüzündeki OCR metninden Türkçe karakterli
/// T.C. Kimlik No, Soyadı ve Adı bilgilerini ayrıştırır.
/// </summary>
public static partial class KimlikOnYuzAyristirici
{
    public static ServiceResult<KimlikMrzBilgisi> Ayristir(string? hamMetin)
    {
        if (string.IsNullOrWhiteSpace(hamMetin))
        {
            return ServiceResult<KimlikMrzBilgisi>.Hata("Ön yüz metni okunamadı.");
        }

        var satirlar = hamMetin
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var tcMatch = TcRegex().Match(hamMetin);
        if (!tcMatch.Success)
        {
            return ServiceResult<KimlikMrzBilgisi>.Hata("11 haneli T.C. Kimlik Numarası bulunamadı.");
        }

        var tc = tcMatch.Value;
        var soyad = EtiketSonrasiDegerBul(satirlar, "SOYAD", "SURNAME");
        var ad = EtiketSonrasiDegerBul(satirlar, "ADI", "AD1", "GIVEN");

        if (string.IsNullOrWhiteSpace(soyad) && string.IsNullOrWhiteSpace(ad))
        {
            return ServiceResult<KimlikMrzBilgisi>.Hata("Ad ve Soyad alanları okunamadı.");
        }

        return ServiceResult<KimlikMrzBilgisi>.Ok(
            new KimlikMrzBilgisi(tc, ad, soyad),
            $"Ön yüz okundu: {ad} {soyad} ({tc})");
    }

    private static string EtiketSonrasiDegerBul(List<string> satirlar, params string[] anahtarlar)
    {
        for (var i = 0; i < satirlar.Count - 1; i++)
        {
            var ust = satirlar[i].ToUpperInvariant()
                .Replace('İ', 'I')
                .Replace('I', 'I');

            if (anahtarlar.Any(k => ust.Contains(k, StringComparison.OrdinalIgnoreCase)))
            {
                for (var j = i + 1; j < Math.Min(i + 3, satirlar.Count); j++)
                {
                    var aday = TemizleKelime(satirlar[j]);
                    if (aday.Length >= 2 && !EtiketSatiriMi(aday))
                    {
                        return aday;
                    }
                }
            }
        }

        return string.Empty;
    }

    private static string TemizleKelime(string satir)
    {
        var temiz = new string(satir.Where(c => char.IsLetter(c) || c == ' ').ToArray()).Trim();
        return MultiSpaceRegex().Replace(temiz, " ");
    }

    private static bool EtiketSatiriMi(string metin)
    {
        var u = metin.ToUpperInvariant();
        return u.Contains("SOYAD") || u.Contains("SURNAME") || u.Contains("GIVEN") ||
               u.Contains("DOĞUM") || u.Contains("BIRTH") || u.Contains("KİMLİK") || u.Contains("TURKEY");
    }

    [GeneratedRegex(@"[1-9]\d{10}")]
    private static partial Regex TcRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();
}
