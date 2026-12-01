using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class OduncIadeViewModel : ViewModelBase
{
    private readonly IOduncService _oduncService;
    private readonly IKitapService _kitapService;
    private readonly IUyeService _uyeService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private string _kitapKodu = string.Empty;

    [ObservableProperty]
    private string _uyeKodu = string.Empty;

    [ObservableProperty]
    private Kitap? _seciliKitap;

    [ObservableProperty]
    private Uye? _seciliUye;

    [ObservableProperty]
    private string _notlar = string.Empty;

    [ObservableProperty]
    private Kitap? _seciliRezerveKitap;

    [ObservableProperty]
    private Uye? _seciliRezerveUye;

    public ObservableCollection<Kitap> MusaitKitaplar { get; } = new();
    public ObservableCollection<Kitap> OduncteKitaplar { get; } = new();
    public ObservableCollection<Uye> TumUyeler { get; } = new();
    public ObservableCollection<Odunc> AktifOduncler { get; } = new();
    public ObservableCollection<Ceza> OdenmemisCezalar { get; } = new();
    public ObservableCollection<RezervasyonDetay> AktifRezervasyonlar { get; } = new();

    public OduncIadeViewModel(
        IOduncService oduncService,
        IKitapService kitapService,
        IUyeService uyeService,
        IRezervasyonService rezervasyonService,
        BildirimYoneticisi bildirim)
    {
        _oduncService = oduncService;
        _kitapService = kitapService;
        _uyeService = uyeService;
        _rezervasyonService = rezervasyonService;
        _bildirim = bildirim;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var kitaplar = await _kitapService.AraAsync();
        var uyeler = await _uyeService.AraAsync();
        var aktifler = await _oduncService.AktifOduncleriGetirAsync();
        var cezalar = await _oduncService.OdenmemisCezalariGetirAsync();
        var rezervasyonlar = await _rezervasyonService.AktifRezervasyonlariGetirAsync();

        MusaitKitaplar.Clear();
        OduncteKitaplar.Clear();
        foreach (var k in kitaplar)
        {
            if (k.MevcutKopya > 0)
            {
                MusaitKitaplar.Add(k);
            }
            else
            {
                OduncteKitaplar.Add(k);
            }
        }

        TumUyeler.Clear();
        foreach (var u in uyeler)
        {
            TumUyeler.Add(u);
        }

        AktifOduncler.Clear();
        foreach (var o in aktifler)
        {
            AktifOduncler.Add(o);
        }

        OdenmemisCezalar.Clear();
        foreach (var c in cezalar)
        {
            OdenmemisCezalar.Add(c);
        }

        AktifRezervasyonlar.Clear();
        foreach (var r in rezervasyonlar)
        {
            AktifRezervasyonlar.Add(r);
        }
    }

    [RelayCommand]
    private async Task OduncVerAsync()
    {
        var kitap = SeciliKitap;
        if (kitap is null && !string.IsNullOrWhiteSpace(KitapKodu))
        {
            kitap = await _kitapService.GetByIsbnOrBarkodAsync(KitapKodu);
        }

        var uye = SeciliUye;
        if (uye is null && !string.IsNullOrWhiteSpace(UyeKodu))
        {
            uye = await _uyeService.GetByTcOrOgrenciNoAsync(UyeKodu);
        }

        if (kitap is null || uye is null)
        {
            _bildirim.Goster("Lütfen geçerli bir kitap (ISBN/Barkod veya listeden) ve üye (T.C./Öğrenci No veya listeden) seçin.", false);
            return;
        }

        var sonuc = await _oduncService.OduncVerAsync(kitap.Id, uye.Id, Notlar);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);

        if (sonuc.Basarili)
        {
            KitapKodu = string.Empty;
            UyeKodu = string.Empty;
            SeciliKitap = null;
            SeciliUye = null;
            Notlar = string.Empty;
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task IadeAlAsync(Odunc? odunc)
    {
        if (odunc is null)
        {
            return;
        }

        var sonuc = await _oduncService.IadeAlAsync(odunc.Id);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task SureUzatAsync(Odunc? odunc)
    {
        if (odunc is null)
        {
            return;
        }

        var sonuc = await _oduncService.SureUzatAsync(odunc.Id);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task CezaOdeAsync(Ceza? ceza)
    {
        if (ceza is null)
        {
            return;
        }

        var sonuc = await _oduncService.CezaOdeAsync(ceza.Id);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task RezerveEtAsync()
    {
        if (SeciliRezerveKitap is null || SeciliRezerveUye is null)
        {
            _bildirim.Goster("Rezervasyon için ödünçteki kitabı ve üyeyi seçin.", false);
            return;
        }

        var sonuc = await _rezervasyonService.OlusturAsync(SeciliRezerveKitap.Id, SeciliRezerveUye.Id);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            SeciliRezerveKitap = null;
            SeciliRezerveUye = null;
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task RezervasyonIptalAsync(RezervasyonDetay? detay)
    {
        if (detay is null)
        {
            return;
        }

        var sonuc = await _rezervasyonService.IptalEtAsync(detay.Rezervasyon.Id);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            await YukleAsync();
        }
    }
}
