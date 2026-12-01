using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneTakip.UI.ViewModels;

namespace KutuphaneTakip.UI.Views;

public partial class UyelerView : UserControl
{
    public UyelerView()
    {
        InitializeComponent();
    }

    private Task KameraIleKimlikOkuAsync(KameraTaramaModu mod)
    {
        return KameraIleOkuIcAsync(mod);
    }

    private async Task KameraIleOkuIcAsync(KameraTaramaModu mod)
    {
        if (DataContext is not UyelerViewModel vm || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        var pencere = new KameraTarayiciWindow(mod);
        var basarili = await pencere.ShowDialog<bool>(owner);
        if (basarili && pencere.OkunanMrz is not null)
        {
            vm.TcKimlik = pencere.OkunanMrz.TcKimlik;
            if (!string.IsNullOrWhiteSpace(pencere.OkunanMrz.Ad)) vm.Ad = pencere.OkunanMrz.Ad;
            if (!string.IsNullOrWhiteSpace(pencere.OkunanMrz.Soyad)) vm.Soyad = pencere.OkunanMrz.Soyad;
        }
    }

    private async void KameraMrz_Click(object? sender, RoutedEventArgs e)
    {
        await KameraIleKimlikOkuAsync(KameraTaramaModu.KimlikMrz);
    }

    private async void KameraOnYuz_Click(object? sender, RoutedEventArgs e)
    {
        await KameraIleKimlikOkuAsync(KameraTaramaModu.KimlikOnYuz);
    }
}
