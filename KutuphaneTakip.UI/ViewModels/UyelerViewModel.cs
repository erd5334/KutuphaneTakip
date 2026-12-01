using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.Services.Parsers;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class UyelerViewModel : ViewModelBase
{
    private readonly IUyeService _uyeService;
    private readonly IOduncService _oduncService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private string _aramaMetni = string.Empty;

    [ObservableProperty]
    private UyeTipi? _filtreUyeTipi;

    [ObservableProperty]
    private Uye? _seciliUye;

    [ObservableProperty]
    private int _duzenlenenId;

    [ObservableProperty]
    private UyeTipi _uyeTipi = UyeTipi.Ogrenci;

    [ObservableProperty]
    private string _ad = string.Empty;

    [ObservableProperty]
    private string _soyad = string.Empty;

    [ObservableProperty]
    private string _tcKimlik = string.Empty;

    [ObservableProperty]
    private string _ogrenciNo = string.Empty;

    [ObservableProperty]
    private string _sinif = string.Empty;

    [ObservableProperty]
    private string _birim = string.Empty;

    [ObservableProperty]
    private string _telefon = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _mrzMetni = string.Empty;

    public bool OgrenciMi => UyeTipi == UyeTipi.Ogrenci;

    public IReadOnlyList<UyeTipi> UyeTipleri { get; } = Enum.GetValues<UyeTipi>();
    public ObservableCollection<Uye> Uyeler { get; } = new();
    public ObservableCollection<Odunc> UyeGecmisi { get; } = new();

    public UyelerViewModel(IUyeService uyeService, IOduncService oduncService, BildirimYoneticisi bildirim)
    {
        _uyeService = uyeService;
        _oduncService = oduncService;
        _bildirim = bildirim;
    }

    partial void OnAramaMetniChanged(string value) => _ = YukleAsync();
    partial void OnFiltreUyeTipiChanged(UyeTipi? value) => _ = YukleAsync();
    partial void OnUyeTipiChanged(UyeTipi value) => OnPropertyChanged(nameof(OgrenciMi));

    partial void OnSeciliUyeChanged(Uye? value)
    {
        if (value is null)
        {
            return;
        }

        DuzenlenenId = value.Id;
        UyeTipi = value.UyeTipi;
        Ad = value.Ad;
        Soyad = value.Soyad;
        TcKimlik = value.TcKimlik ?? string.Empty;
        OgrenciNo = value.OgrenciNo ?? string.Empty;
        Sinif = value.Sinif ?? string.Empty;
        Birim = value.Birim ?? string.Empty;
        Telefon = value.Telefon ?? string.Empty;
        Email = value.Email ?? string.Empty;

        _ = UyeGecmisiniYukleAsync(value.Id);
    }

    private async Task UyeGecmisiniYukleAsync(int uyeId)
    {
        var gecmis = await _oduncService.UyeGecmisiniGetirAsync(uyeId);
        UyeGecmisi.Clear();
        foreach (var item in gecmis)
        {
            UyeGecmisi.Add(item);
        }
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var sonuc = await _uyeService.AraAsync(AramaMetni, FiltreUyeTipi);
        Uyeler.Clear();
        foreach (var uye in sonuc)
        {
            Uyeler.Add(uye);
        }
    }

    [RelayCommand]
    private void MrzCoz()
    {
        var sonuc = KimlikMrzAyristirici.Ayristir(MrzMetni);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            return;
        }

        TcKimlik = sonuc.Veri.TcKimlik;
        if (!string.IsNullOrWhiteSpace(sonuc.Veri.Ad)) Ad = sonuc.Veri.Ad;
        if (!string.IsNullOrWhiteSpace(sonuc.Veri.Soyad)) Soyad = sonuc.Veri.Soyad;
        MrzMetni = string.Empty;
    }

    [RelayCommand]
    private void TumunuFiltrele()
    {
        FiltreUyeTipi = null;
    }

    [RelayCommand]
    private void YeniForm()
    {
        SeciliUye = null;
        DuzenlenenId = 0;
        UyeTipi = UyeTipi.Ogrenci;
        Ad = string.Empty;
        Soyad = string.Empty;
        TcKimlik = string.Empty;
        OgrenciNo = string.Empty;
        Sinif = string.Empty;
        Birim = string.Empty;
        Telefon = string.Empty;
        Email = string.Empty;
    }

    [RelayCommand]
    private async Task KaydetAsync()
    {
        var uye = new Uye
        {
            Id = DuzenlenenId,
            UyeTipi = UyeTipi,
            Ad = Ad,
            Soyad = Soyad,
            TcKimlik = TcKimlik,
            OgrenciNo = OgrenciNo,
            Sinif = Sinif,
            Birim = Birim,
            Telefon = Telefon,
            Email = Email
        };

        var sonuc = DuzenlenenId == 0
            ? await _uyeService.EkleAsync(uye)
            : await _uyeService.GuncelleAsync(uye);

        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            YeniForm();
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task SilAsync()
    {
        if (DuzenlenenId == 0)
        {
            return;
        }

        var sonuc = await _uyeService.SilAsync(DuzenlenenId);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            YeniForm();
            await YukleAsync();
        }
    }
}
