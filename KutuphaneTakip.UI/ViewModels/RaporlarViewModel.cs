using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Services.Implementations;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;

namespace KutuphaneTakip.UI.ViewModels;

public partial class RaporlarViewModel : ViewModelBase
{
    private readonly IRaporVeAktarimService _raporService;
    private readonly IBarkodEtiketServisi _barkodServisi;
    private readonly BildirimYoneticisi _bildirim;

    [ObservableProperty]
    private int _toplamOduncSayisi;

    [ObservableProperty]
    private int _aktifOduncSayisi;

    [ObservableProperty]
    private int _gecikenOduncSayisi;

    [ObservableProperty]
    private decimal _toplamOdenmemisCeza;

    public ObservableCollection<PopulerKitapOzet> EnCokOkunanKitaplar { get; } = new();
    public ObservableCollection<AktifUyeOzet> EnAktifUyeler { get; } = new();

    public RaporlarViewModel(
        IRaporVeAktarimService raporService,
        IBarkodEtiketServisi barkodServisi,
        BildirimYoneticisi bildirim)
    {
        _raporService = raporService;
        _barkodServisi = barkodServisi;
        _bildirim = bildirim;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var ozet = await _raporService.RaporOzetiGetirAsync();
        ToplamOduncSayisi = ozet.ToplamOduncSayisi;
        AktifOduncSayisi = ozet.AktifOduncSayisi;
        GecikenOduncSayisi = ozet.GecikenOduncSayisi;
        ToplamOdenmemisCeza = ozet.ToplamOdenmemisCeza;

        EnCokOkunanKitaplar.Clear();
        foreach (var k in ozet.EnCokOkunanKitaplar)
        {
            EnCokOkunanKitaplar.Add(k);
        }

        EnAktifUyeler.Clear();
        foreach (var u in ozet.EnAktifUyeler)
        {
            EnAktifUyeler.Add(u);
        }
    }

    public async Task KitapDisaAktarAsync(string dosyaYolu)
    {
        var sonuc = await _raporService.KitaplarExcelDisaAktarAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }

    public async Task UyeDisaAktarAsync(string dosyaYolu)
    {
        var sonuc = await _raporService.UyelerExcelDisaAktarAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }

    public async Task GecikenDisaAktarAsync(string dosyaYolu)
    {
        var sonuc = await _raporService.GecikenlerExcelDisaAktarAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }

    public async Task KitapIceAktarAsync(string dosyaYolu)
    {
        var sonuc = await _raporService.KitaplarExcelIceAktarAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        await YukleAsync();
    }

    public async Task UyeIceAktarAsync(string dosyaYolu)
    {
        var sonuc = await _raporService.UyelerExcelIceAktarAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
        await YukleAsync();
    }

    public async Task BarkodPdfOlusturAsync(string dosyaYolu)
    {
        var sonuc = await _barkodServisi.BarkodEtiketleriPdfOlusturAsync(dosyaYolu);
        _bildirim.Goster(sonuc.Mesaj, sonuc.Basarili);
    }
}
