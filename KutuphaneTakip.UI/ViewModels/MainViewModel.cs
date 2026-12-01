using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace KutuphaneTakip.UI.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAyarService _ayarService;
    private readonly IAuthService _authService;
    private CancellationTokenSource? _bildirimCts;

    [ObservableProperty]
    private ViewModelBase? _aktifSayfa;

    [ObservableProperty]
    private Kullanici? _aktifKullanici;

    [ObservableProperty]
    private bool _girisYapildiMi;

    [ObservableProperty]
    private bool _sidebarAcikMi = true;

    [ObservableProperty]
    private bool _koyuTemaMi;

    [ObservableProperty]
    private string _aktifSayfaBasligi = "Giriş";

    [ObservableProperty]
    private string _bildirimMesaji = string.Empty;

    [ObservableProperty]
    private bool _bildirimGorunurMu;

    [ObservableProperty]
    private bool _bildirimBasariliMi = true;

    public bool AdminMi => AktifKullanici?.Rol == KullaniciRol.Admin;

    public MainViewModel(
        IServiceProvider serviceProvider,
        IAyarService ayarService,
        IAuthService authService,
        BildirimYoneticisi bildirimYoneticisi)
    {
        _serviceProvider = serviceProvider;
        _ayarService = ayarService;
        _authService = authService;
        _koyuTemaMi = Application.Current?.RequestedThemeVariant == ThemeVariant.Dark;

        bildirimYoneticisi.BildirimGeldi += (mesaj, basarili) => _ = BildirimGosterAsync(mesaj, basarili);

        GirisEkraniniAc();
    }

    public void GirisBasarili(Kullanici kullanici)
    {
        AktifKullanici = kullanici;
        GirisYapildiMi = true;
        OnPropertyChanged(nameof(AdminMi));
        DashboardAc();
    }

    private void GirisEkraniniAc()
    {
        var girisVm = _serviceProvider.GetRequiredService<GirisViewModel>();
        girisVm.GirisBasarili += GirisBasarili;
        AktifSayfa = girisVm;
        AktifSayfaBasligi = "Giriş";
    }

    [RelayCommand]
    private void SidebarGecis()
    {
        SidebarAcikMi = !SidebarAcikMi;
    }

    [RelayCommand]
    private async Task TemaDegistirAsync()
    {
        KoyuTemaMi = !KoyuTemaMi;
        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = KoyuTemaMi ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        await _ayarService.AyarGuncelleAsync("Tema", KoyuTemaMi ? "Dark" : "Light");
    }

    [RelayCommand]
    private void DashboardAc()
    {
        var vm = _serviceProvider.GetRequiredService<DashboardViewModel>();
        AktifSayfa = vm;
        AktifSayfaBasligi = "Gösterge Paneli";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private void KitaplarAc()
    {
        var vm = _serviceProvider.GetRequiredService<KitaplarViewModel>();
        vm.DetayAcIstendi += KitapDetayAc;
        AktifSayfa = vm;
        AktifSayfaBasligi = "Kitap Kataloğu";
        _ = vm.YukleAsync();
    }

    public void KitapDetayAc(Kitap kitap)
    {
        var vm = _serviceProvider.GetRequiredService<KitapDetayViewModel>();
        vm.Yukle(kitap);
        vm.GeriDonIstendi += KitaplarAc;
        AktifSayfa = vm;
        AktifSayfaBasligi = $"Kitap Detayı — {kitap.Ad}";
    }

    [RelayCommand]
    private void UyelerAc()
    {
        var vm = _serviceProvider.GetRequiredService<UyelerViewModel>();
        AktifSayfa = vm;
        AktifSayfaBasligi = "Üye Yönetimi";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private void OduncIadeAc()
    {
        var vm = _serviceProvider.GetRequiredService<OduncIadeViewModel>();
        AktifSayfa = vm;
        AktifSayfaBasligi = "Ödünç & İade Masası";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private void RaporlarAc()
    {
        var vm = _serviceProvider.GetRequiredService<RaporlarViewModel>();
        AktifSayfa = vm;
        AktifSayfaBasligi = "Raporlar & Excel";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private void KullanicilarAc()
    {
        var vm = _serviceProvider.GetRequiredService<KullanicilarViewModel>();
        if (AktifKullanici is not null)
        {
            vm.AktifKullaniciAyarla(AktifKullanici.Id);
        }

        AktifSayfa = vm;
        AktifSayfaBasligi = "Personel Yönetimi";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private void AyarlarAc()
    {
        var vm = _serviceProvider.GetRequiredService<AyarlarViewModel>();
        AktifSayfa = vm;
        AktifSayfaBasligi = "Sistem Ayarları";
        _ = vm.YukleAsync();
    }

    [RelayCommand]
    private async Task CikisYapAsync()
    {
        await _authService.OturumuUnutAsync(App.OturumDosyaYolu);
        AktifKullanici = null;
        GirisYapildiMi = false;
        OnPropertyChanged(nameof(AdminMi));
        GirisEkraniniAc();
    }

    private async Task BildirimGosterAsync(string mesaj, bool basarili)
    {
        _bildirimCts?.Cancel();
        _bildirimCts = new CancellationTokenSource();
        var token = _bildirimCts.Token;

        BildirimMesaji = mesaj;
        BildirimBasariliMi = basarili;
        BildirimGorunurMu = true;

        try
        {
            await Task.Delay(3500, token);
            BildirimGorunurMu = false;
        }
        catch (TaskCanceledException)
        {
        }
    }
}
