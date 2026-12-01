using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class KitaplarViewModel : ViewModelBase
{
    private readonly IKitapService _kitapService;
    private readonly IIsbnBilgiService _isbnBilgiService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private string _aramaMetni = string.Empty;

    [ObservableProperty]
    private Kitap? _seciliKitap;

    [ObservableProperty]
    private int _duzenlenenId;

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
    private string _rafKonumu = string.Empty;

    [ObservableProperty]
    private int _toplamKopya = 1;

    [ObservableProperty]
    private string? _kapakYolu;

    [ObservableProperty]
    private Bitmap? _kapakOnizleme;

    [ObservableProperty]
    private string? _kaynak;

    [ObservableProperty]
    private bool _isbnAraniyorMu;

    [ObservableProperty]
    private string _aramaDurumMesaji = string.Empty;

    [ObservableProperty]
    private bool _secimBekliyorMu;

    [ObservableProperty]
    private IsbnKitapBilgisi? _kasifSonucu;

    [ObservableProperty]
    private IsbnKitapBilgisi? _drSonucu;

    [ObservableProperty]
    private IsbnKitapBilgisi? _yedekSonucu;

    public bool KasifVarMi => KasifSonucu is not null;
    public bool DrVarMi => DrSonucu is not null;
    public bool IkisiDeVarMi => KasifSonucu is not null && DrSonucu is not null;
    public bool YedekVarMi => YedekSonucu is not null;

    partial void OnKasifSonucuChanged(IsbnKitapBilgisi? value)
    {
        OnPropertyChanged(nameof(KasifVarMi));
        OnPropertyChanged(nameof(IkisiDeVarMi));
    }

    partial void OnDrSonucuChanged(IsbnKitapBilgisi? value)
    {
        OnPropertyChanged(nameof(DrVarMi));
        OnPropertyChanged(nameof(IkisiDeVarMi));
    }

    partial void OnYedekSonucuChanged(IsbnKitapBilgisi? value)
    {
        OnPropertyChanged(nameof(YedekVarMi));
    }

    partial void OnKapakYoluChanged(string? value)
    {
        KapakOnizleme?.Dispose();
        KapakOnizleme = !string.IsNullOrWhiteSpace(value) && File.Exists(value)
            ? new Bitmap(value)
            : null;
    }

    public ObservableCollection<Kitap> Kitaplar { get; } = new();
    public ObservableCollection<string> MevcutRaflar { get; } = new();
    public ObservableCollection<string> MevcutKategoriler { get; } = new();

    public event System.Action<Kitap>? DetayAcIstendi;

    [RelayCommand]
    private void DetayAc()
    {
        if (SeciliKitap is not null)
        {
            DetayAcIstendi?.Invoke(SeciliKitap);
        }
    }

    public KitaplarViewModel(IKitapService kitapService, IIsbnBilgiService isbnBilgiService, BildirimYoneticisi bildirim)
    {
        _kitapService = kitapService;
        _isbnBilgiService = isbnBilgiService;
        _bildirim = bildirim;
    }

    partial void OnAramaMetniChanged(string value)
    {
        _ = YukleAsync();
    }

    partial void OnSeciliKitapChanged(Kitap? value)
    {
        if (value is null)
        {
            return;
        }

        DuzenlenenId = value.Id;
        Isbn = value.ISBN;
        Barkod = value.Barkod ?? string.Empty;
        Ad = value.Ad;
        Yazar = value.Yazar;
        YayinEvi = value.YayinEvi ?? string.Empty;
        BasimYili = value.BasimYili?.ToString() ?? string.Empty;
        SayfaSayisi = value.SayfaSayisi?.ToString() ?? string.Empty;
        Kategori = value.Kategori ?? string.Empty;
        RafKonumu = value.RafKonumu ?? string.Empty;
        ToplamKopya = value.ToplamKopya;
        KapakYolu = value.KapakYolu;
        Kaynak = value.Kaynak;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var sonuc = await _kitapService.AraAsync(AramaMetni);
        Kitaplar.Clear();
        foreach (var kitap in sonuc)
        {
            Kitaplar.Add(kitap);
        }

        if (string.IsNullOrWhiteSpace(AramaMetni))
        {
            MevcutRaflar.Clear();
            foreach (var raf in sonuc.Select(k => k.RafKonumu).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().OrderBy(r => r))
            {
                MevcutRaflar.Add(raf!);
            }

            MevcutKategoriler.Clear();
            foreach (var kat in sonuc.Select(k => k.Kategori).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c))
            {
                MevcutKategoriler.Add(kat!);
            }
        }
    }

    [RelayCommand]
    private void YeniForm()
    {
        SeciliKitap = null;
        DuzenlenenId = 0;
        Isbn = string.Empty;
        Barkod = string.Empty;
        Ad = string.Empty;
        Yazar = string.Empty;
        YayinEvi = string.Empty;
        BasimYili = string.Empty;
        SayfaSayisi = string.Empty;
        Kategori = string.Empty;
        RafKonumu = string.Empty;
        ToplamKopya = 1;
        KapakYolu = null;
        Kaynak = null;
    }

    [RelayCommand]
    private async Task IsbnGetirAsync()
    {
        IsbnAraniyorMu = true;
        SecimBekliyorMu = false;
        KasifSonucu = null;
        DrSonucu = null;
        YedekSonucu = null;
        AramaDurumMesaji = "Milli Kütüphane (Kâşif) ve D&R taranıyor, lütfen bekleyiniz...";

        try
        {
            var sonuc = await _isbnBilgiService.IsbnCokluSorgulaAsync(Isbn);
            if (!sonuc.Basarili || sonuc.Veri is null)
            {
                _bildirim.Goster(sonuc.Mesaj, false);
                return;
            }

            var veri = sonuc.Veri;
            KasifSonucu = veri.Kasif;
            DrSonucu = veri.Dr;
            YedekSonucu = veri.Yedek;
            SecimBekliyorMu = KasifVarMi || DrVarMi || YedekVarMi;

            _bildirim.Goster(sonuc.Mesaj, true);
        }
        finally
        {
            IsbnAraniyorMu = false;
            AramaDurumMesaji = string.Empty;
        }
    }

    [RelayCommand]
    private void KasifSec()
    {
        if (KasifSonucu is null) return;
        BilgiyiUygula(KasifSonucu);
        SecimBekliyorMu = false;
    }

    [RelayCommand]
    private void DrSec()
    {
        if (DrSonucu is null) return;
        BilgiyiUygula(DrSonucu);
        SecimBekliyorMu = false;
    }

    [RelayCommand]
    private void YedekSec()
    {
        if (YedekSonucu is null) return;
        BilgiyiUygula(YedekSonucu);
        SecimBekliyorMu = false;
    }

    [RelayCommand]
    private void SecimIptal()
    {
        SecimBekliyorMu = false;
    }

    [RelayCommand]
    private void BirlestirSec()
    {
        if (KasifSonucu is null || DrSonucu is null) return;
        var birlesik = KasifSonucu with
        {
            Kategori = !string.IsNullOrWhiteSpace(KasifSonucu.Kategori) ? KasifSonucu.Kategori : DrSonucu.Kategori,
            KapakYolu = KasifSonucu.KapakYolu ?? DrSonucu.KapakYolu,
            YayinEvi = !string.IsNullOrWhiteSpace(KasifSonucu.YayinEvi) ? KasifSonucu.YayinEvi : DrSonucu.YayinEvi,
            BasimYili = KasifSonucu.BasimYili ?? DrSonucu.BasimYili,
            SayfaSayisi = KasifSonucu.SayfaSayisi ?? DrSonucu.SayfaSayisi,
            Kaynak = "Kâşif + D&R"
        };
        BilgiyiUygula(birlesik);
        SecimBekliyorMu = false;
    }

    private void BilgiyiUygula(IsbnKitapBilgisi bilgi)
    {
        Isbn = bilgi.ISBN;
        Ad = bilgi.Ad;
        Yazar = bilgi.Yazar;
        YayinEvi = bilgi.YayinEvi ?? string.Empty;
        BasimYili = bilgi.BasimYili?.ToString() ?? string.Empty;
        SayfaSayisi = bilgi.SayfaSayisi?.ToString() ?? string.Empty;
        Kategori = bilgi.Kategori ?? string.Empty;
        KapakYolu = bilgi.KapakYolu;
        Kaynak = bilgi.Kaynak;
    }

    [RelayCommand]
    private async Task KaydetAsync()
    {
        var kitap = new Kitap
        {
            Id = DuzenlenenId,
            ISBN = Isbn,
            Barkod = Barkod,
            Ad = Ad,
            Yazar = Yazar,
            YayinEvi = YayinEvi,
            BasimYili = int.TryParse(BasimYili, out var yil) ? yil : null,
            SayfaSayisi = int.TryParse(SayfaSayisi, out var sayfa) ? sayfa : null,
            Kategori = Kategori,
            RafKonumu = RafKonumu,
            ToplamKopya = ToplamKopya,
            MevcutKopya = SeciliKitap?.MevcutKopya ?? ToplamKopya,
            KapakYolu = KapakYolu,
            Kaynak = string.IsNullOrWhiteSpace(Kaynak) ? "Manuel" : Kaynak,
            Durum = SeciliKitap?.Durum ?? KitapDurum.Musait
        };

        var sonuc = DuzenlenenId == 0
            ? await _kitapService.EkleAsync(kitap)
            : await _kitapService.GuncelleAsync(kitap);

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

        var sonuc = await _kitapService.SilAsync(DuzenlenenId);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            YeniForm();
            await YukleAsync();
        }
    }
}
