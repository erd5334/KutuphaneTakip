using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class GirisViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private string _kullaniciAdi = string.Empty;

    [ObservableProperty]
    private string _parola = string.Empty;

    [ObservableProperty]
    private string _hataMesaji = string.Empty;

    [ObservableProperty]
    private bool _beniHatirla = true;

    [ObservableProperty]
    private bool _yukleniyorMu;

    public event Action<Kullanici>? GirisBasarili;

    public GirisViewModel(IAuthService authService, BildirimYoneticisi bildirim)
    {
        _authService = authService;
        _bildirim = bildirim;
    }

    [RelayCommand]
    private async Task GirisYapAsync()
    {
        HataMesaji = string.Empty;
        YukleniyorMu = true;

        try
        {
            var sonuc = await _authService.GirisYapAsync(KullaniciAdi, Parola);
            if (!sonuc.Basarili || sonuc.Veri is null)
            {
                HataMesaji = sonuc.Mesaj;
                return;
            }

            if (BeniHatirla)
            {
                await _authService.OturumuHatirlaAsync(sonuc.Veri.Id, App.OturumDosyaYolu);
            }

            _bildirim.Goster(sonuc.Mesaj, true);
            GirisBasarili?.Invoke(sonuc.Veri);
        }
        finally
        {
            YukleniyorMu = false;
        }
    }
}
