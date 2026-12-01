using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneTakip.UI.ViewModels;

namespace KutuphaneTakip.UI.Views;

public partial class OduncIadeView : UserControl
{
    public OduncIadeView()
    {
        InitializeComponent();
    }

    private async void KameraKitap_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not OduncIadeViewModel vm || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        var pencere = new KameraTarayiciWindow(KameraTaramaModu.Barkod);
        var basarili = await pencere.ShowDialog<bool>(owner);
        if (basarili && !string.IsNullOrWhiteSpace(pencere.OkunanBarkod))
        {
            vm.KitapKodu = pencere.OkunanBarkod;
        }
    }
}
