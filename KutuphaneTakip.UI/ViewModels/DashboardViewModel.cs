using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Services.Interfaces;

namespace KutuphaneTakip.UI.ViewModels;

public record KitapVitrinKarti(Kitap Kitap, Bitmap? Kapak);

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IKitapService _kitapService;
    private readonly IUyeService _uyeService;
    private readonly IOduncService _oduncService;

    [ObservableProperty]
    private int _toplamKitap;

    [ObservableProperty]
    private int _toplamUye;

    [ObservableProperty]
    private int _aktifOduncSayisi;

    [ObservableProperty]
    private int _gecikenSayisi;

    public ObservableCollection<KitapVitrinKarti> VitrinKitaplar { get; } = new();
    public ObservableCollection<Odunc> Gecikenler { get; } = new();
    public ObservableCollection<Odunc> AktifOduncler { get; } = new();

    public DashboardViewModel(IKitapService kitapService, IUyeService uyeService, IOduncService oduncService)
    {
        _kitapService = kitapService;
        _uyeService = uyeService;
        _oduncService = oduncService;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        var kitaplar = await _kitapService.AraAsync();
        var uyeler = await _uyeService.AraAsync();
        var aktifler = await _oduncService.AktifOduncleriGetirAsync();
        var gecikenler = await _oduncService.GecikenleriGetirAsync();

        ToplamKitap = kitaplar.Count;
        ToplamUye = uyeler.Count;
        AktifOduncSayisi = aktifler.Count;
        GecikenSayisi = gecikenler.Count;

        foreach (var eski in VitrinKitaplar)
        {
            eski.Kapak?.Dispose();
        }
        VitrinKitaplar.Clear();
        foreach (var k in kitaplar.OrderByDescending(x => x.Id).Take(8))
        {
            Bitmap? kapak = !string.IsNullOrWhiteSpace(k.KapakYolu) && File.Exists(k.KapakYolu)
                ? new Bitmap(k.KapakYolu)
                : null;
            VitrinKitaplar.Add(new KitapVitrinKarti(k, kapak));
        }

        Gecikenler.Clear();
        foreach (var item in gecikenler)
        {
            Gecikenler.Add(item);
        }

        AktifOduncler.Clear();
        foreach (var item in aktifler)
        {
            AktifOduncler.Add(item);
        }
    }
}
