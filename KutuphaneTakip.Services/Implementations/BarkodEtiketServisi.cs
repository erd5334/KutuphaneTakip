using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KutuphaneTakip.Services.Implementations;

public interface IBarkodEtiketServisi
{
    Task<ServiceResult<int>> BarkodEtiketleriPdfOlusturAsync(string dosyaYolu, CancellationToken cancellationToken = default);
}

/// <summary>
/// Kütüphane kitapları için A4 sayfasına 3 sütunlu Code-39 barkod etiketleri PDF'i üretir.
/// </summary>
public class BarkodEtiketServisi : IBarkodEtiketServisi
{
    private readonly IUnitOfWork _unitOfWork;

    // Standart Code-39 desenleri ('n' = dar, 'w' = geniş)
    private static readonly Dictionary<char, string> Code39Tablosu = new()
    {
        ['0'] = "nnnwwnwnn", ['1'] = "wnnwnnnnw", ['2'] = "nnwwnnnnw", ['3'] = "wnwwnnnnn",
        ['4'] = "nnnwwnnnw", ['5'] = "wnnwwnnnn", ['6'] = "nnwwwnnnn", ['7'] = "nnnwnnwnw",
        ['8'] = "wnnwnnwnn", ['9'] = "nnwwnnwnn", ['A'] = "wnnnnwnnw", ['B'] = "nnwnnwnnw",
        ['C'] = "wnwnnwnnn", ['D'] = "nnnnwwnnw", ['E'] = "wnnnwwnnn", ['F'] = "nnwnwwnnn",
        ['G'] = "nnnnnwwnw", ['H'] = "wnnnnwwnn", ['I'] = "nnwnnwwnn", ['J'] = "nnnnwwwnn",
        ['K'] = "wnnnnnnww", ['L'] = "nnwnnnnww", ['M'] = "wnwnnnnwn", ['N'] = "nnnnwnnww",
        ['O'] = "wnnnwnnwn", ['P'] = "nnwnwnnwn", ['Q'] = "nnnnnnwww", ['R'] = "wnnnnnwwn",
        ['S'] = "nnwnnnwwn", ['T'] = "nnnnwnwwn", ['U'] = "wwnnnnnnw", ['V'] = "nwwnnnnnw",
        ['W'] = "wwwnnnnnn", ['X'] = "nwnnwnnnw", ['Y'] = "wwnnwnnnn", ['Z'] = "nwwnwnnnn",
        ['-'] = "nwnnnnwnw", ['.'] = "wwnnnnwnn", [' '] = "nwwnnnwnn", ['*'] = "nwnnwnwnn"
    };

    public BarkodEtiketServisi(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<ServiceResult<int>> BarkodEtiketleriPdfOlusturAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        var kitaplar = await _unitOfWork.Kitaplar.GetAllAsync(true, cancellationToken);
        if (kitaplar.Count == 0)
        {
            return ServiceResult<int>.Hata("Etiket oluşturulacak kitap bulunamadı.");
        }

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(12, Unit.Millimetre);

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    foreach (var kitap in kitaplar)
                    {
                        var kod = string.IsNullOrWhiteSpace(kitap.Barkod) ? kitap.ISBN : kitap.Barkod!;
                        var svg = Code39SvgUret(kod);

                        table.Cell().Padding(3).Border(0.75f).BorderColor(Colors.Grey.Lighten1).Padding(6).Column(col =>
                        {
                            col.Spacing(2);
                            col.Item().Text(kitap.Ad).FontSize(8.5f).Bold().ClampLines(1);
                            col.Item().Text($"{kitap.Yazar} {(string.IsNullOrWhiteSpace(kitap.RafKonumu) ? "" : $"• Raf: {kitap.RafKonumu}")}")
                                .FontSize(7).FontColor(Colors.Grey.Darken1).ClampLines(1);
                            col.Item().Height(26).Svg(svg);
                            col.Item().AlignCenter().Text(kod).FontSize(8).FontFamily("Consolas");
                        });
                    }
                });
            });
        }).GeneratePdf(dosyaYolu);

        return ServiceResult<int>.Ok(kitaplar.Count, $"{kitaplar.Count} kitap için barkod etiketi PDF'i oluşturuldu.");
    }

    private static string Code39SvgUret(string metin)
    {
        var temiz = new string(metin.ToUpperInvariant().Where(c => Code39Tablosu.ContainsKey(c) && c != '*').ToArray());
        if (string.IsNullOrWhiteSpace(temiz))
        {
            temiz = "0000";
        }

        var tam = $"*{temiz}*";
        var x = 0;
        var rects = new System.Text.StringBuilder();

        foreach (var ch in tam)
        {
            var desen = Code39Tablosu[ch];
            for (var i = 0; i < desen.Length; i++)
            {
                var genislik = desen[i] == 'w' ? 3 : 1;
                if (i % 2 == 0)
                {
                    rects.Append($"<rect x=\"{x}\" y=\"0\" width=\"{genislik}\" height=\"40\" fill=\"#000000\"/>");
                }
                x += genislik;
            }
            x += 1; // karakter arası boşluk
        }

        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {x} 40\" preserveAspectRatio=\"none\">{rects}</svg>";
    }
}
