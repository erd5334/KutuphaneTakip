using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using KutuphaneTakip.UI.ViewModels;

namespace KutuphaneTakip.UI.Views;

public partial class RaporlarView : UserControl
{
    private static readonly FilePickerFileType ExcelTipi = new("Excel Dosyası")
    {
        Patterns = new[] { "*.xlsx" }
    };

    public RaporlarView()
    {
        InitializeComponent();
    }

    private async void KitapDisaAktar_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RaporlarViewModel vm && await KaydetYoluSecAsync("Kitaplar.xlsx") is string yol)
        {
            await vm.KitapDisaAktarAsync(yol);
        }
    }

    private async void UyeDisaAktar_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RaporlarViewModel vm && await KaydetYoluSecAsync("Uyeler.xlsx") is string yol)
        {
            await vm.UyeDisaAktarAsync(yol);
        }
    }

    private async void GecikenDisaAktar_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RaporlarViewModel vm && await KaydetYoluSecAsync("Gecikenler.xlsx") is string yol)
        {
            await vm.GecikenDisaAktarAsync(yol);
        }
    }

    private async void KitapIceAktar_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RaporlarViewModel vm && await AcYoluSecAsync() is string yol)
        {
            await vm.KitapIceAktarAsync(yol);
        }
    }

    private async void UyeIceAktar_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RaporlarViewModel vm && await AcYoluSecAsync() is string yol)
        {
            await vm.UyeIceAktarAsync(yol);
        }
    }

    private async void BarkodPdf_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.StorageProvider is null || DataContext is not RaporlarViewModel vm) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Barkod Etiketleri PDF Kaydet",
            SuggestedFileName = "BarkodEtiketleri.pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = new List<FilePickerFileType>
            {
                new("PDF Dosyası") { Patterns = new[] { "*.pdf" } }
            }
        });

        if (file?.Path.LocalPath is string yol)
        {
            await vm.BarkodPdfOlusturAsync(yol);
        }
    }

    private async Task<string?> KaydetYoluSecAsync(string varsayilanAd)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.StorageProvider is null) return null;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Excel Dosyası Kaydet",
            SuggestedFileName = varsayilanAd,
            DefaultExtension = "xlsx",
            FileTypeChoices = new List<FilePickerFileType> { ExcelTipi }
        });

        return file?.Path.LocalPath;
    }

    private async Task<string?> AcYoluSecAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.StorageProvider is null) return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Excel Dosyası Seç",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { ExcelTipi }
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }
}
