using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using KutuphaneTakip.UI.ViewModels;

namespace KutuphaneTakip.UI.Views;

public partial class KitaplarView : UserControl
{
    public KitaplarView()
    {
        InitializeComponent();
    }

    private void KitapListesi_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is KitaplarViewModel vm && vm.DetayAcCommand.CanExecute(null))
        {
            vm.DetayAcCommand.Execute(null);
        }
    }

    private async void KameraIsbn_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not KitaplarViewModel vm || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        var pencere = new KameraTarayiciWindow(KameraTaramaModu.Barkod);
        var basarili = await pencere.ShowDialog<bool>(owner);
        if (basarili && !string.IsNullOrWhiteSpace(pencere.OkunanBarkod))
        {
            vm.Isbn = pencere.OkunanBarkod;
            if (vm.IsbnGetirCommand.CanExecute(null))
            {
                await vm.IsbnGetirCommand.ExecuteAsync(null);
            }
        }
    }
}
