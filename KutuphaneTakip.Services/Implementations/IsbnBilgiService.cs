using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.Services.Implementations;

/// <summary>
/// ISBN üzerinden D&amp;R (Türkçe katalog), OpenLibrary ve Google Books API'lerinden
/// kitap bilgisi ve kapak görseli çeker. İnternet olmadığında zarif hata döner.
/// </summary>
public partial class IsbnBilgiService : IIsbnBilgiService
{
    private readonly HttpClient _httpClient;
    private readonly KasifTarayiciServisi? _kasifServisi;
    private readonly string _kapakKlasoru;

    public IsbnBilgiService(HttpClient httpClient, string? kapakKlasoru = null, KasifTarayiciServisi? kasifServisi = null)
    {
        _httpClient = httpClient;
        _kasifServisi = kasifServisi;
        _kapakKlasoru = kapakKlasoru ?? Path.Combine(AppContext.BaseDirectory, "covers");
    }

    public async Task<ServiceResult<IsbnKitapBilgisi>> IsbnIleGetirAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var temizIsbn = new string((isbn ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
        if (temizIsbn.Length is not (10 or 13))
        {
            return ServiceResult<IsbnKitapBilgisi>.Hata("Geçerli bir 10 veya 13 haneli ISBN giriniz.");
        }

        var googleRateLimit = false;

        try
        {
            // 1. Öncelik: Milli Kütüphane Kâşif (gerçek tarayıcı oturumu)
            if (_kasifServisi is not null)
            {
                var kasifBilgi = await _kasifServisi.IsbnSorgulaAsync(temizIsbn, cancellationToken);
                if (kasifBilgi is not null)
                {
                    // Kâşif'ten veri geldiyse D&R/OpenLibrary'den kapak görseli varsa tamamlamayı dene
                    var drKapak = await DrComTrSorgulaAsync(temizIsbn, cancellationToken);
                    if (drKapak?.KapakYolu is not null)
                    {
                        kasifBilgi = kasifBilgi with { KapakYolu = drKapak.KapakYolu };
                    }

                    return ServiceResult<IsbnKitapBilgisi>.Ok(kasifBilgi, "Kitap bilgisi Milli Kütüphane (Kâşif) üzerinden getirildi.");
                }
            }

            // 2. Yedek: D&R Türkiye kataloğu
            var drBilgi = await DrComTrSorgulaAsync(temizIsbn, cancellationToken);
            if (drBilgi is not null)
            {
                return ServiceResult<IsbnKitapBilgisi>.Ok(drBilgi, "Kitap bilgisi D&R kataloğundan getirildi.");
            }

            // 2. OpenLibrary
            var openLibrary = await OpenLibrarySorgulaAsync(temizIsbn, cancellationToken);
            if (openLibrary is not null)
            {
                return ServiceResult<IsbnKitapBilgisi>.Ok(openLibrary, "Kitap bilgisi OpenLibrary üzerinden getirildi.");
            }

            // 3. Google Books
            var (googleBooks, rateLimited) = await GoogleBooksSorgulaAsync(temizIsbn, cancellationToken);
            googleRateLimit = rateLimited;
            if (googleBooks is not null)
            {
                return ServiceResult<IsbnKitapBilgisi>.Ok(googleBooks, "Kitap bilgisi Google Books üzerinden getirildi.");
            }

            return googleRateLimit
                ? ServiceResult<IsbnKitapBilgisi>.Hata("Kitap Kâşif, D&R ve OpenLibrary'de bulunamadı; Google Books anlık istek sınırına (429) takıldı.")
                : ServiceResult<IsbnKitapBilgisi>.Hata("Bu ISBN için çevrimiçi kaynaklarda kayıt bulunamadı.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ServiceResult<IsbnKitapBilgisi>.Hata("Çevrimiçi kitap servisine erişilemedi (internet bağlantısını kontrol edin).");
        }
    }

    public async Task<ServiceResult<IsbnCokluSonuc>> IsbnCokluSorgulaAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var temizIsbn = new string((isbn ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
        if (temizIsbn.Length is not (10 or 13))
        {
            return ServiceResult<IsbnCokluSonuc>.Hata("Geçerli bir 10 veya 13 haneli ISBN giriniz.");
        }

        try
        {
            var kasifTask = _kasifServisi is not null
                ? _kasifServisi.IsbnSorgulaAsync(temizIsbn, cancellationToken)
                : Task.FromResult<IsbnKitapBilgisi?>(null);
            var drTask = DrComTrSorgulaAsync(temizIsbn, cancellationToken);

            await Task.WhenAll(kasifTask, drTask);

            var kasif = kasifTask.Result;
            var dr = drTask.Result;

            if (kasif is not null || dr is not null)
            {
                var mesaj = kasif is not null && dr is not null
                    ? "Hem Milli Kütüphane (Kâşif) hem D&R üzerinde kayıt bulundu. Kaynak seçebilirsiniz."
                    : kasif is not null
                        ? "Kitap bilgisi Milli Kütüphane (Kâşif) üzerinden getirildi."
                        : "Kitap bilgisi D&R kataloğundan getirildi.";

                return ServiceResult<IsbnCokluSonuc>.Ok(new IsbnCokluSonuc(kasif, dr, null), mesaj);
            }

            var openLibrary = await OpenLibrarySorgulaAsync(temizIsbn, cancellationToken);
            if (openLibrary is not null)
            {
                return ServiceResult<IsbnCokluSonuc>.Ok(
                    new IsbnCokluSonuc(null, null, openLibrary),
                    "Kitap bilgisi OpenLibrary üzerinden getirildi.");
            }

            var (googleBooks, rateLimited) = await GoogleBooksSorgulaAsync(temizIsbn, cancellationToken);
            if (googleBooks is not null)
            {
                return ServiceResult<IsbnCokluSonuc>.Ok(
                    new IsbnCokluSonuc(null, null, googleBooks),
                    "Kitap bilgisi Google Books üzerinden getirildi.");
            }

            return rateLimited
                ? ServiceResult<IsbnCokluSonuc>.Hata("Kitap Kâşif, D&R ve OpenLibrary'de bulunamadı; Google Books anlık istek sınırına (429) takıldı.")
                : ServiceResult<IsbnCokluSonuc>.Hata("Bu ISBN için çevrimiçi kaynaklarda kayıt bulunamadı.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ServiceResult<IsbnCokluSonuc>.Hata("Çevrimiçi kitap servisine erişilemedi (internet bağlantısını kontrol edin).");
        }
    }

    private async Task<IsbnKitapBilgisi?> DrComTrSorgulaAsync(string isbn, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://www.dr.com.tr/search?q={isbn}");
            request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
            request.Headers.TryAddWithoutValidation("Accept-Language", "tr-TR,tr;q=0.9,en;q=0.8");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var ldMatches = LdJsonRegex().Matches(html);
            if (ldMatches.Count == 0)
            {
                return null;
            }

            string? ad = null;
            string yazar = "Bilinmeyen Yazar";
            string? yayinEvi = null;
            int? basimYili = null;
            int? sayfaSayisi = null;
            string? kategori = null;
            string? kapakUrl = null;

            foreach (Match match in ldMatches)
            {
                var jsonText = match.Groups[1].Value.Trim()
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Replace("\t", " ");
                if (string.IsNullOrWhiteSpace(jsonText))
                {
                    continue;
                }

                try
                {
                    using var doc = JsonDocument.Parse(jsonText, new JsonDocumentOptions { AllowTrailingCommas = true });
                    var elements = doc.RootElement.ValueKind == JsonValueKind.Array
                        ? doc.RootElement.EnumerateArray().ToArray()
                        : new[] { doc.RootElement };

                    foreach (var el in elements)
                    {
                        if (el.TryGetProperty("@type", out var typeEl))
                        {
                            var typeText = typeEl.ToString();
                            if (typeText.Contains("Book", StringComparison.OrdinalIgnoreCase))
                            {
                                ad = el.TryGetProperty("name", out var n) ? WebUtility.HtmlDecode(n.GetString()) : null;
                                if (el.TryGetProperty("author", out var auth) && auth.TryGetProperty("name", out var an))
                                {
                                    var authName = WebUtility.HtmlDecode(an.GetString());
                                    if (!string.IsNullOrWhiteSpace(authName))
                                    {
                                        yazar = authName;
                                    }
                                }

                                if (el.TryGetProperty("publisher", out var pub) && pub.TryGetProperty("name", out var pn))
                                {
                                    yayinEvi = WebUtility.HtmlDecode(pn.GetString());
                                }

                                if (el.TryGetProperty("datePublished", out var dp) && int.TryParse(dp.GetString(), out var yil))
                                {
                                    basimYili = yil;
                                }

                                if (el.TryGetProperty("numberOfPages", out var np))
                                {
                                    if (np.ValueKind == JsonValueKind.Number && np.TryGetInt32(out var s))
                                    {
                                        sayfaSayisi = s;
                                    }
                                    else if (np.ValueKind == JsonValueKind.String && int.TryParse(np.GetString(), out var s2))
                                    {
                                        sayfaSayisi = s2;
                                    }
                                }

                                if (el.TryGetProperty("image", out var img))
                                {
                                    if (img.ValueKind == JsonValueKind.Array && img.GetArrayLength() > 0)
                                    {
                                        kapakUrl = img[0].GetString();
                                    }
                                    else if (img.ValueKind == JsonValueKind.String)
                                    {
                                        kapakUrl = img.GetString();
                                    }
                                }
                            }
                            else if (typeText.Contains("BreadcrumbList", StringComparison.OrdinalIgnoreCase) &&
                                     el.TryGetProperty("itemListElement", out var items) &&
                                     items.ValueKind == JsonValueKind.Array &&
                                     items.GetArrayLength() > 1)
                            {
                                var second = items[1];
                                if (second.TryGetProperty("item", out var itemObj) && itemObj.TryGetProperty("name", out var catName))
                                {
                                    kategori = WebUtility.HtmlDecode(catName.GetString());
                                }
                            }
                        }
                    }
                }
                catch (JsonException)
                {
                }
            }

            if (string.IsNullOrWhiteSpace(ad))
            {
                return null;
            }

            string? kapakYolu = null;
            if (!string.IsNullOrWhiteSpace(kapakUrl))
            {
                kapakYolu = await KapakIndirAsync(isbn, kapakUrl, cancellationToken);
            }

            return new IsbnKitapBilgisi(isbn, ad.Trim(), yazar.Trim(), yayinEvi?.Trim(), basimYili, sayfaSayisi, kategori?.Trim(), kapakYolu, "D&R");
        }
        catch
        {
            return null;
        }
    }

    private async Task<IsbnKitapBilgisi?> OpenLibrarySorgulaAsync(string isbn, CancellationToken cancellationToken)
    {
        var url = $"https://openlibrary.org/api/books?bibkeys=ISBN:{isbn}&format=json&jscmd=data";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!doc.RootElement.TryGetProperty($"ISBN:{isbn}", out var bookEl))
        {
            return null;
        }

        var ad = bookEl.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
        if (string.IsNullOrWhiteSpace(ad))
        {
            return null;
        }

        var yazar = "Bilinmeyen Yazar";
        if (bookEl.TryGetProperty("authors", out var authors) && authors.ValueKind == JsonValueKind.Array && authors.GetArrayLength() > 0)
        {
            yazar = string.Join(", ", authors.EnumerateArray()
                .Select(a => a.TryGetProperty("name", out var n) ? n.GetString() : null)
                .Where(n => !string.IsNullOrWhiteSpace(n)));
        }

        string? yayinEvi = null;
        if (bookEl.TryGetProperty("publishers", out var pubs) && pubs.ValueKind == JsonValueKind.Array && pubs.GetArrayLength() > 0)
        {
            yayinEvi = pubs[0].TryGetProperty("name", out var pn) ? pn.GetString() : null;
        }

        int? sayfa = bookEl.TryGetProperty("number_of_pages", out var pagesEl) && pagesEl.TryGetInt32(out var p) ? p : null;

        int? basimYili = null;
        if (bookEl.TryGetProperty("publish_date", out var pd) && pd.GetString() is string pdStr)
        {
            var yilStr = new string(pdStr.Where(char.IsDigit).TakeLast(4).ToArray());
            if (int.TryParse(yilStr, out var yil) && yil >= 1400 && yil <= DateTime.UtcNow.Year + 1)
            {
                basimYili = yil;
            }
        }

        string? kategori = null;
        if (bookEl.TryGetProperty("subjects", out var subs) && subs.ValueKind == JsonValueKind.Array && subs.GetArrayLength() > 0)
        {
            kategori = subs[0].TryGetProperty("name", out var sn) ? sn.GetString() : null;
        }

        string? kapakYolu = null;
        if (bookEl.TryGetProperty("cover", out var cover) && cover.TryGetProperty("medium", out var medUrl) && medUrl.GetString() is string coverUrl)
        {
            kapakYolu = await KapakIndirAsync(isbn, coverUrl, cancellationToken);
        }

        return new IsbnKitapBilgisi(isbn, ad, yazar, yayinEvi, basimYili, sayfa, kategori, kapakYolu, "OpenLibrary");
    }

    private async Task<(IsbnKitapBilgisi? Bilgi, bool RateLimited)> GoogleBooksSorgulaAsync(string isbn, CancellationToken cancellationToken)
    {
        var url = $"https://www.googleapis.com/books/v1/volumes?q=isbn:{isbn}";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        if ((int)response.StatusCode == 429)
        {
            return (null, true);
        }

        if (!response.IsSuccessStatusCode)
        {
            return (null, false);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!doc.RootElement.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
        {
            return (null, false);
        }

        if (!items[0].TryGetProperty("volumeInfo", out var info))
        {
            return (null, false);
        }

        var ad = info.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
        if (string.IsNullOrWhiteSpace(ad))
        {
            return (null, false);
        }

        var yazar = "Bilinmeyen Yazar";
        if (info.TryGetProperty("authors", out var authors) && authors.ValueKind == JsonValueKind.Array && authors.GetArrayLength() > 0)
        {
            yazar = string.Join(", ", authors.EnumerateArray().Select(a => a.GetString()).Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        var yayinEvi = info.TryGetProperty("publisher", out var pub) ? pub.GetString() : null;
        int? sayfa = info.TryGetProperty("pageCount", out var pc) && pc.TryGetInt32(out var p) ? p : null;

        int? basimYili = null;
        if (info.TryGetProperty("publishedDate", out var pd) && pd.GetString() is string pdStr && pdStr.Length >= 4)
        {
            if (int.TryParse(pdStr[..4], out var yil))
            {
                basimYili = yil;
            }
        }

        string? kategori = null;
        if (info.TryGetProperty("categories", out var cats) && cats.ValueKind == JsonValueKind.Array && cats.GetArrayLength() > 0)
        {
            kategori = cats[0].GetString();
        }

        string? kapakYolu = null;
        if (info.TryGetProperty("imageLinks", out var imgs) && imgs.TryGetProperty("thumbnail", out var thumb) && thumb.GetString() is string imgUrl)
        {
            kapakYolu = await KapakIndirAsync(isbn, imgUrl.Replace("http://", "https://"), cancellationToken);
        }

        return (new IsbnKitapBilgisi(isbn, ad, yazar, yayinEvi, basimYili, sayfa, kategori, kapakYolu, "Google Books"), false);
    }

    private async Task<string?> KapakIndirAsync(string isbn, string imageUrl, CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(_kapakKlasoru);
            var hedefYol = Path.Combine(_kapakKlasoru, $"{isbn}.jpg");
            var bytes = await _httpClient.GetByteArrayAsync(imageUrl, cancellationToken);
            if (bytes.Length == 0)
            {
                return null;
            }

            await File.WriteAllBytesAsync(hedefYol, bytes, cancellationToken);
            return hedefYol;
        }
        catch
        {
            return null;
        }
    }

    [GeneratedRegex(@"<script[^>]*type=[""']application/ld\+json[""'][^>]*>(.*?)</script>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex LdJsonRegex();
}
