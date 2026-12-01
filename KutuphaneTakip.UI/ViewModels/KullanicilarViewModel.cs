using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class KullanicilarViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly BildirimYoneticisi _bildirim;
    private int _aktifKullaniciId;

    [ObservableProperty]
    private string _kullaniciAdi = string.Empty;

    [ObservableProperty]
    private string _adSoyad = string.Empty;

    [ObservableProperty]
    private string _parola = string.Empty;

    [ObservableProperty]
    private KullaniciRol _rol = KullaniciRol.Gorevli;

    [ObservableProperty]
    private Kullanici? _seciliKullanici;

    [ObservableProperty]
    private string _yeniParola = string.Empty;

    public IReadOnlyList<KullaniciRol> Roller { get; } = Enum.GetValues<KullaniciRol>();
    public ObservableCollection<Kullanici> Kullanicilar { get; } = new();

    public KullanicilarViewModel(IAuthService authService, BildirimYoneticisi bildirim)
    {
        _authService = authService;
        _bildirim = bildirim;
    }

    public void AktifKullaniciAyarla(int aktifKullaniciId)
    {
        _aktifKullaniciId = aktifKullaniciId;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var liste = await _authService.TumKullanicilariGetirAsync();
        Kullanicilar.Clear();
        foreach (var k in liste)
        {
            Kullanicilar.Add(k);
        }
    }

    [RelayCommand]
    private async Task EkleAsync()
    {
        var sonuc = await _authService.KullaniciOlusturAsync(KullaniciAdi, Parola, AdSoyad, Rol);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            KullaniciAdi = string.Empty;
            AdSoyad = string.Empty;
            Parola = string.Empty;
            Rol = KullaniciRol.Gorevli;
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task ParolaSifirlaAsync()
    {
        if (SeciliKullanici is null)
        {
            _bildirim.Goster("Parolası sıfırlanacak personeli seçin.", false);
            return;
        }

        var sonuc = await _authService.ParolaSifirlaAsync(SeciliKullanici.Id, YeniParola);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            YeniParola = string.Empty;
        }
    }

    [RelayCommand]
    private async Task SilAsync(Kullanici? kullanici)
    {
        var hedef = kullanici ?? SeciliKullanici;
        if (hedef is null)
        {
            return;
        }

        var sonuc = await _authService.KullaniciSilAsync(hedef.Id, _aktifKullaniciId);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            await YukleAsync();
        }
    }
}
