using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class KitapDetayViewModel : ViewModelBase
{
    private readonly IKitapService _kitapService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private int _kitapId;

    [ObservableProperty]
    private string _isbn = string.Empty;

    [ObservableProperty]
    private string _barkod = string.Empty;

    [ObservableProperty]
    private string _ad = string.Empty;

    [ObservableProperty]
    private string _yazar = string.Empty;

    [ObservableProperty]
    private string _yayinEvi = string.Empty;

    [ObservableProperty]
    private string _basimYili = string.Empty;

    [ObservableProperty]
    private string _sayfaSayisi = string.Empty;

    [ObservableProperty]
    private string _kategori = string.Empty;

    [ObservableProperty]
    private string _dil = string.Empty;

    [ObservableProperty]
    private string _rafKonumu = string.Empty;

    [ObservableProperty]
    private string _aciklama = string.Empty;

    [ObservableProperty]
    private int _toplamKopya = 1;

    [ObservableProperty]
    private int _mevcutKopya = 1;

    [ObservableProperty]
    private KitapDurum _durum = KitapDurum.Musait;

    [ObservableProperty]
    private string _kaynak = "Manuel";

    [ObservableProperty]
    private string? _kapakYolu;

    [ObservableProperty]
    private Bitmap? _kapakOnizleme;

    public IReadOnlyList<KitapDurum> Durumlar { get; } = Enum.GetValues<KitapDurum>();

    public event Action? GeriDonIstendi;

    public KitapDetayViewModel(IKitapService kitapService, BildirimYoneticisi bildirim)
    {
        _kitapService = kitapService;
        _bildirim = bildirim;
    }

    partial void OnKapakYoluChanged(string? value)
    {
        KapakOnizleme?.Dispose();
        KapakOnizleme = !string.IsNullOrWhiteSpace(value) && File.Exists(value)
            ? new Bitmap(value)
            : null;
    }

    public void Yukle(Kitap kitap)
    {
        KitapId = kitap.Id;
        Isbn = kitap.ISBN;
        Barkod = kitap.Barkod ?? string.Empty;
        Ad = kitap.Ad;
        Yazar = kitap.Yazar;
        YayinEvi = kitap.YayinEvi ?? string.Empty;
        BasimYili = kitap.BasimYili?.ToString() ?? string.Empty;
        SayfaSayisi = kitap.SayfaSayisi?.ToString() ?? string.Empty;
        Kategori = kitap.Kategori ?? string.Empty;
        Dil = kitap.Dil ?? string.Empty;
        RafKonumu = kitap.RafKonumu ?? string.Empty;
        Aciklama = kitap.Aciklama ?? string.Empty;
        ToplamKopya = kitap.ToplamKopya;
        MevcutKopya = kitap.MevcutKopya;
        Durum = kitap.Durum;
        Kaynak = string.IsNullOrWhiteSpace(kitap.Kaynak) ? "Manuel" : kitap.Kaynak;
        KapakYolu = kitap.KapakYolu;
    }

    [RelayCommand]
    private void GeriDon()
    {
        GeriDonIstendi?.Invoke();
    }

    [RelayCommand]
    private async Task KaydetAsync()
    {
        var guncel = new Kitap
        {
            Id = KitapId,
            ISBN = Isbn,
            Barkod = Barkod,
            Ad = Ad,
            Yazar = Yazar,
            YayinEvi = YayinEvi,
            BasimYili = int.TryParse(BasimYili, out var yil) ? yil : null,
            SayfaSayisi = int.TryParse(SayfaSayisi, out var sayfa) ? sayfa : null,
            Kategori = Kategori,
            Dil = Dil,
            RafKonumu = RafKonumu,
            Aciklama = Aciklama,
            ToplamKopya = ToplamKopya,
            MevcutKopya = MevcutKopya,
            Durum = Durum,
            KapakYolu = KapakYolu,
            Kaynak = Kaynak
        };

        var sonuc = await _kitapService.GuncelleAsync(guncel);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }

    [RelayCommand]
    private async Task SilAsync()
    {
        var sonuc = await _kitapService.SilAsync(KitapId);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            GeriDonIstendi?.Invoke();
        }
    }

    [RelayCommand]
    private async Task KaliciSilAsync()
    {
        var sonuc = await _kitapService.KaliciSilAsync(KitapId);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            GeriDonIstendi?.Invoke();
        }
    }
}
