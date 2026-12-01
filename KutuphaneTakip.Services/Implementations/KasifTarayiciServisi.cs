using System.Net;
using System.Text.Json;
using KutuphaneTakip.Services.Interfaces;
using Microsoft.Playwright;

namespace KutuphaneTakip.Services.Implementations;

/// <summary>
/// Milli Kütüphane Kâşif (kasif.mkutup.gov.tr) sistemini gerçek bir headless tarayıcı
/// oturumu (Playwright) üzerinden sorgular ve ISBN bilgilerini çeker.
/// </summary>
public class KasifTarayiciServisi : IAsyncDisposable
{
    private readonly SemaphoreSlim _kilit = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    public string? SonDiagnostik { get; private set; }

    public async Task<IsbnKitapBilgisi?> IsbnSorgulaAsync(string isbn, CancellationToken cancellationToken = default)
    {
        await _kilit.WaitAsync(cancellationToken);
        try
        {
            var browser = await TarayiciAlAsync();
            if (browser is null)
            {
                return null;
            }

            await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                Locale = "tr-TR",
                UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36"
            });

            var page = await context.NewPageAsync();
            page.SetDefaultTimeout(25000);

            var yanitTask = page.WaitForResponseAsync(
                r => r.Url.Contains("OpacArama.aspx/IcerikGetir", StringComparison.OrdinalIgnoreCase) && r.Status == 200);

            await page.GotoAsync("https://kasif.mkutup.gov.tr/DetayliArama.aspx", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
            await page.WaitForSelectorAsync("#makadi");
            await page.SelectOptionAsync("#drpFirst", "4");
            await page.FillAsync("#makadi", isbn);
            await page.PressAsync("#makadi", "Enter");

            var response = await yanitTask;
            var json = await response.TextAsync();
            SonDiagnostik = json.Length > 800 ? json[..800] : json;

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("d", out var d))
            {
                return null;
            }

            if (d.ValueKind == JsonValueKind.Array)
            {
                if (d.GetArrayLength() == 0)
                {
                    return null;
                }

                d = d[0];
            }

            var kayit = d;
            if (d.TryGetProperty("ParLst", out var parLst) && parLst.ValueKind == JsonValueKind.Array && parLst.GetArrayLength() > 0)
            {
                kayit = parLst[0];
            }

            var ad = Oku(kayit, "ArananKelime", "EserAd", "EserAdi", "Baslik", "Title", "DergiAd");
            if (string.IsNullOrWhiteSpace(ad))
            {
                return null;
            }

            ad = ad.Trim().TrimEnd('/', ':').Trim();

            var yazar = Oku(kayit, "YazarAd", "YazarAdi", "Yazar") ?? "Bilinmeyen Yazar";
            yazar = YazarAdSoyadDuzenle(yazar);

            var yayinEvi = Oku(kayit, "YayinEvi", "Yayinevi");
            if (string.Equals(yayinEvi, "yayinevi", StringComparison.OrdinalIgnoreCase))
            {
                yayinEvi = null;
            }

            var konu = Oku(kayit, "Konu", "KonuBaslik");
            int? basimYili = null;
            int? sayfa = null;

            // Kâşif künye formatı: "İstanbul : Semerkand Çocuk, 2016. 106 s. : "
            var yayinYeri = Oku(kayit, "YayinYeri");
            if (!string.IsNullOrWhiteSpace(yayinYeri))
            {
                if (string.IsNullOrWhiteSpace(yayinEvi))
                {
                    var ikiNokta = yayinYeri.IndexOf(':');
                    if (ikiNokta >= 0)
                    {
                        var sonrasi = yayinYeri[(ikiNokta + 1)..];
                        var virgul = sonrasi.IndexOf(',');
                        var aday = (virgul >= 0 ? sonrasi[..virgul] : sonrasi).Trim().TrimEnd('.');
                        if (!string.IsNullOrWhiteSpace(aday))
                        {
                            yayinEvi = aday;
                        }
                    }
                }

                var yilMatch = System.Text.RegularExpressions.Regex.Match(yayinYeri, @"\b(19\d{2}|20\d{2})\b");
                if (yilMatch.Success && int.TryParse(yilMatch.Value, out var yil))
                {
                    basimYili = yil;
                }

                var sayfaMatch = System.Text.RegularExpressions.Regex.Match(yayinYeri, @"\b(\d{1,5})\s*s\.");
                if (sayfaMatch.Success && int.TryParse(sayfaMatch.Groups[1].Value, out var s))
                {
                    sayfa = s;
                }
            }

            if (!basimYili.HasValue)
            {
                var tarihStr = Oku(kayit, "YayinTarihi", "BasimYili");
                if (!string.IsNullOrWhiteSpace(tarihStr))
                {
                    var rakamlar = new string(tarihStr.Where(char.IsDigit).Take(4).ToArray());
                    if (int.TryParse(rakamlar, out var yil) && yil >= 1400 && yil <= DateTime.UtcNow.Year + 1)
                    {
                        basimYili = yil;
                    }
                }
            }

            if (!sayfa.HasValue)
            {
                var sayfaStr = Oku(kayit, "Sayfa", "SayfaSayisi", "SayfaAraligi");
                if (!string.IsNullOrWhiteSpace(sayfaStr))
                {
                    var rakamlar = new string(sayfaStr.Where(char.IsDigit).ToArray());
                    if (int.TryParse(rakamlar, out var s) && s > 0 && s < 20000)
                    {
                        sayfa = s;
                    }
                }
            }

            return new IsbnKitapBilgisi(
                isbn,
                WebUtility.HtmlDecode(ad),
                WebUtility.HtmlDecode(yazar),
                yayinEvi is null ? null : WebUtility.HtmlDecode(yayinEvi).Trim(),
                basimYili,
                sayfa,
                konu is null ? null : WebUtility.HtmlDecode(konu).Trim(),
                null,
                "Milli Kütüphane (Kâşif)");
        }
        catch (Exception ex)
        {
            SonDiagnostik = ex.ToString();
            return null;
        }
        finally
        {
            _kilit.Release();
        }
    }

    private async Task<IBrowser?> TarayiciAlAsync()
    {
        if (_browser is { IsConnected: true })
        {
            return _browser;
        }

        _playwright ??= await Playwright.CreateAsync();

        // Önce sistemde kurulu Edge / Chrome dene, yoksa Playwright Chromium kullan
        foreach (var channel in new string?[] { "msedge", "chrome", null })
        {
            try
            {
                _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = true,
                    Channel = channel
                });
                return _browser;
            }
            catch
            {
            }
        }

        return null;
    }

    private static string YazarAdSoyadDuzenle(string hamYazar)
    {
        var temiz = WebUtility.HtmlDecode(hamYazar).Trim().TrimEnd(',');
        if (string.IsNullOrWhiteSpace(temiz))
        {
            return "Bilinmeyen Yazar";
        }

        // MARC formatı: "Soyad, Ad" veya "Soyad1, Ad1, Soyad2, Ad2"
        var parcalar = temiz.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parcalar.Length == 2)
        {
            return $"{parcalar[1]} {parcalar[0]}".Trim();
        }

        if (parcalar.Length >= 4)
        {
            var yazarlar = new List<string>();
            for (var i = 0; i + 1 < parcalar.Length; i += 2)
            {
                yazarlar.Add($"{parcalar[i + 1]} {parcalar[i]}".Trim());
            }

            if (parcalar.Length % 2 == 1)
            {
                yazarlar.Add(parcalar[^1]);
            }

            return string.Join(", ", yazarlar);
        }

        return temiz;
    }

    private static string? Oku(JsonElement el, params string[] alanlar)
    {
        foreach (var alan in alanlar)
        {
            if (el.TryGetProperty(alan, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                var val = prop.GetString();
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }
        }

        return null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        _kilit.Dispose();
        GC.SuppressFinalize(this);
    }
}
