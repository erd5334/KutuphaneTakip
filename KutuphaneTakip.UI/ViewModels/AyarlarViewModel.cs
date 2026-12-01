using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class AyarlarViewModel : ViewModelBase
{
    private readonly IAyarService _ayarService;
    private readonly IVeritabaniYonetimService _veritabaniService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private int _oduncSuresiGun = 14;

    [ObservableProperty]
    private int _maksimumKitapSayisi = 3;

    [ObservableProperty]
    private decimal _gunlukCezaTutari = 5m;

    [ObservableProperty]
    private int _maksimumUzatmaSayisi = 2;

    [ObservableProperty]
    private string _veritabaniYolu = App.VeritabaniYolu;

    [ObservableProperty]
    private string _sifirlamaOnay = string.Empty;

    [ObservableProperty]
    private bool _personelleriKoru = true;

    public AyarlarViewModel(
        IAyarService ayarService,
        IVeritabaniYonetimService veritabaniService,
        BildirimYoneticisi bildirim)
    {
        _ayarService = ayarService;
        _veritabaniService = veritabaniService;
        _bildirim = bildirim;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        OduncSuresiGun = await _ayarService.IntDegerGetirAsync("OduncSuresiGun", 14);
        MaksimumKitapSayisi = await _ayarService.IntDegerGetirAsync("MaksimumKitapSayisi", 3);
        GunlukCezaTutari = await _ayarService.DecimalDegerGetirAsync("GunlukCezaTutari", 5m);
        MaksimumUzatmaSayisi = await _ayarService.IntDegerGetirAsync("MaksimumUzatmaSayisi", 2);
    }

    [RelayCommand]
    private async Task KaydetAsync()
    {
        await _ayarService.AyarGuncelleAsync("OduncSuresiGun", OduncSuresiGun.ToString());
        await _ayarService.AyarGuncelleAsync("MaksimumKitapSayisi", MaksimumKitapSayisi.ToString());
        await _ayarService.AyarGuncelleAsync("GunlukCezaTutari", GunlukCezaTutari.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await _ayarService.AyarGuncelleAsync("MaksimumUzatmaSayisi", MaksimumUzatmaSayisi.ToString());

        _bildirim.Goster("Sistem ayarları kaydedildi.", true);
    }

    [RelayCommand]
    private void YedekAl()
    {
        if (!File.Exists(App.VeritabaniYolu))
        {
            _bildirim.Goster("Yedeklenecek veritabanı dosyası bulunamadı.", false);
            return;
        }

        var yedekKlasoru = Path.Combine(Path.GetDirectoryName(App.VeritabaniYolu)!, "backups");
        Directory.CreateDirectory(yedekKlasoru);

        var hedef = Path.Combine(yedekKlasoru, $"kutuphane_yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db");
        File.Copy(App.VeritabaniYolu, hedef, overwrite: true);

        _bildirim.Goster($"Yedek alındı: {Path.GetFileName(hedef)}", true);
    }

    [RelayCommand]
    private async Task VeritabaniniSifirlaAsync()
    {
        if (!string.Equals(SifirlamaOnay.Trim(), "SIFIRLA", StringComparison.OrdinalIgnoreCase))
        {
            _bildirim.Goster("Onaylamak için kutuya 'SIFIRLA' yazmalısınız.", false);
            return;
        }

        var sonuc = await _veritabaniService.VeritabaniniSifirlaAsync(PersonelleriKoru);
        SifirlamaOnay = string.Empty;
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }
}
