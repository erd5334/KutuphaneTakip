using KutuphaneTakip.Services.Implementations;

namespace KutuphaneTakip.Tests.Services;

public class KasifLiveTests
{
    [Fact]
    [Trait("Category", "Live")]
    public async Task Kasif_GercekTarayiciIleIsbnSorgula()
    {
        await using var kasif = new KasifTarayiciServisi();
        var sonuc1 = await kasif.IsbnSorgulaAsync("9786051592138");
        Assert.NotNull(sonuc1);
    }

    [Fact]
    [Trait("Category", "Live")]
    public async Task CokluSorgu_KasifVeDrIkisiDeDonmeli()
    {
        await using var kasif = new KasifTarayiciServisi();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        var servis = new IsbnBilgiService(http, Path.GetTempPath(), kasif);

        var sonuc = await servis.IsbnCokluSorgulaAsync("9786051592138");
        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.NotNull(sonuc.Veri);
        Assert.True(sonuc.Veri!.Kasif is not null && sonuc.Veri.Dr is not null,
            $"Kasif={sonuc.Veri.Kasif?.Ad ?? "NULL"}, Dr={sonuc.Veri.Dr?.Ad ?? "NULL"}, Yedek={sonuc.Veri.Yedek?.Ad ?? "NULL"}");
    }
}
