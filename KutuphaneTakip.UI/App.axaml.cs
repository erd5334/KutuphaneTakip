using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Data.UnitOfWork;
using KutuphaneTakip.Services.Implementations;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.UI.Services;
using KutuphaneTakip.UI.ViewModels;
using KutuphaneTakip.UI.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KutuphaneTakip.UI;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static string VeritabaniYolu { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "KutuphaneTakip",
        "kutuphane.db");

    public static string OturumDosyaYolu { get; } = Path.Combine(
        Path.GetDirectoryName(VeritabaniYolu)!,
        "session.json");

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var serviceCollection = new ServiceCollection();
        ServisleriKaydet(serviceCollection);
        Services = serviceCollection.BuildServiceProvider();

        Directory.CreateDirectory(Path.GetDirectoryName(VeritabaniYolu)!);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainVm = Services.GetRequiredService<MainViewModel>();
            var mainWindow = new MainWindow
            {
                DataContext = mainVm
            };
            mainWindow.Opened += async (_, _) => await BaslatAsync(mainVm);
            desktop.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task BaslatAsync(MainViewModel mainVm)
    {
        try
        {
            using (var scope = Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<KutuphaneDbContext>();
                await db.Database.MigrateAsync();

                var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
                await auth.VarsayilanAdminOlusturAsync();

                var ayar = scope.ServiceProvider.GetRequiredService<IAyarService>();
                var tema = await ayar.DegerGetirAsync("Tema", "Light");
                RequestedThemeVariant = string.Equals(tema, "Dark", StringComparison.OrdinalIgnoreCase)
                    ? ThemeVariant.Dark
                    : ThemeVariant.Light;
            }

            var girisAuth = Services.GetRequiredService<IAuthService>();
            var otomatikGiris = await girisAuth.TokenIleGirisYapAsync(OturumDosyaYolu);
            if (otomatikGiris.Basarili && otomatikGiris.Veri is not null)
            {
                mainVm.GirisBasarili(otomatikGiris.Veri);
            }
        }
        catch (Exception ex)
        {
            Services.GetRequiredService<BildirimYoneticisi>().Goster($"Başlatma hatası: {ex.Message}", false);
        }
    }

    private static void ServisleriKaydet(IServiceCollection services)
    {
        services.AddDbContext<KutuphaneDbContext>(
            options => options.UseSqlite($"Data Source={VeritabaniYolu}"),
            ServiceLifetime.Transient);

        services.AddTransient<IUnitOfWork, UnitOfWork>();
        services.AddTransient<IAyarService, AyarService>();
        services.AddTransient<IAuthService, AuthService>();
        services.AddTransient<IKitapService, KitapService>();
        services.AddTransient<IUyeService, UyeService>();
        services.AddTransient<IOduncService, OduncService>();
        services.AddTransient<IRezervasyonService, RezervasyonService>();
        services.AddTransient<IRaporVeAktarimService, RaporVeAktarimService>();
        services.AddTransient<IBarkodEtiketServisi, BarkodEtiketServisi>();
        services.AddTransient<IVeritabaniYonetimService, VeritabaniYonetimService>();

        services.AddSingleton(new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All
        })
        {
            Timeout = TimeSpan.FromSeconds(15)
        });
        services.AddSingleton<KasifTarayiciServisi>();
        services.AddTransient<IIsbnBilgiService>(sp =>
            new IsbnBilgiService(
                sp.GetRequiredService<HttpClient>(),
                Path.Combine(Path.GetDirectoryName(VeritabaniYolu)!, "covers"),
                sp.GetRequiredService<KasifTarayiciServisi>()));

        services.AddSingleton<BildirimYoneticisi>();

        services.AddSingleton<MainViewModel>();
        services.AddTransient<GirisViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<KitaplarViewModel>();
        services.AddTransient<KitapDetayViewModel>();
        services.AddTransient<UyelerViewModel>();
        services.AddTransient<OduncIadeViewModel>();
        services.AddTransient<RaporlarViewModel>();
        services.AddTransient<KullanicilarViewModel>();
        services.AddTransient<AyarlarViewModel>();
    }
}
