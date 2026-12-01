using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using KutuphaneTakip.Services.Parsers;
using OpenCvSharp;
using Tesseract;
using ZXing;
using ZXing.Common;

namespace KutuphaneTakip.UI.Views;

public enum KameraTaramaModu
{
    Barkod = 1,
    KimlikMrz = 2,
    KimlikOnYuz = 3
}

public partial class KameraTarayiciWindow : Avalonia.Controls.Window
{
    private readonly KameraTaramaModu _mod;
    private CancellationTokenSource? _cts;
    private Task? _kameraTask;
    private WriteableBitmap? _bitmap;
    private int _seciliKameraIndeksi;

    public string? OkunanBarkod { get; private set; }
    public KimlikMrzBilgisi? OkunanMrz { get; private set; }

    public KameraTarayiciWindow() : this(KameraTaramaModu.Barkod)
    {
    }

    public KameraTarayiciWindow(KameraTaramaModu mod)
    {
        _mod = mod;
        InitializeComponent();

        if (_mod == KameraTaramaModu.KimlikMrz)
        {
            Title = "Kamera ile T.C. Kimlik MRZ Okuma";
            MrzRehber.IsVisible = true;
            IpucuText.Text = "Kimliğin arkasındaki 3 satırlık yazıyı yeşil kutuya hizalayın.";
        }
        else if (_mod == KameraTaramaModu.KimlikOnYuz)
        {
            Title = "Kamera ile Kimlik Ön Yüz Okuma (Türkçe)";
            OnYuzRehber.IsVisible = true;
            IpucuText.Text = "Kimliğin ön yüzünü (T.C. No, Soyadı, Adı) mavi çerçeveye netçe yaklaştırın.";
        }
        else
        {
            Title = "Kamera ile Barkod / ISBN Okuma";
        }

        Opened += (_, _) => Baslat();
        Closing += (_, _) => Durdur();
    }

    private void Baslat()
    {
        var kameralar = new List<string> { "Kamera 0 (Varsayılan)", "Kamera 1 (Harici / Telefon)", "Kamera 2" };
        KameraCombo.ItemsSource = kameralar;
        KameraCombo.SelectedIndex = 0;
    }

    private void KameraCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (KameraCombo.SelectedIndex < 0)
        {
            return;
        }

        _seciliKameraIndeksi = KameraCombo.SelectedIndex;
        KamerayiYenidenBaslat();
    }

    private void KamerayiYenidenBaslat()
    {
        Durdur();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var index = _seciliKameraIndeksi;
        _kameraTask = Task.Run(() => KameraDongusu(index, token), token);
    }

    private void KameraDongusu(int kameraIndex, CancellationToken token)
    {
        using var capture = new VideoCapture(kameraIndex);
        if (!capture.IsOpened())
        {
            Dispatcher.UIThread.Post(() => DurumText.Text = $"Kamera {kameraIndex} açılamadı. Başka kamera seçin.");
            return;
        }

        capture.FrameWidth = 1280;
        capture.FrameHeight = 720;

        Dispatcher.UIThread.Post(() => DurumText.Text = $"Kamera {kameraIndex} aktif — taranıyor...");

        var barcodeReader = new BarcodeReaderGeneric
        {
            AutoRotate = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = new List<BarcodeFormat>
                {
                    BarcodeFormat.EAN_13,
                    BarcodeFormat.EAN_8,
                    BarcodeFormat.CODE_128,
                    BarcodeFormat.CODE_39,
                    BarcodeFormat.QR_CODE
                }
            }
        };

        TesseractEngine? ocrEngine = null;
        if (_mod is KameraTaramaModu.KimlikMrz or KameraTaramaModu.KimlikOnYuz)
        {
            var tessDataYolu = Path.Combine(AppContext.BaseDirectory, "Assets", "tessdata");
            if (Directory.Exists(tessDataYolu))
            {
                if (_mod == KameraTaramaModu.KimlikMrz)
                {
                    ocrEngine = new TesseractEngine(tessDataYolu, "eng", EngineMode.Default);
                    ocrEngine.SetVariable("tessedit_char_whitelist", "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789<");
                }
                else
                {
                    ocrEngine = new TesseractEngine(tessDataYolu, "tur", EngineMode.Default);
                }
            }
            else
            {
                Dispatcher.UIThread.Post(() => DurumText.Text = "OCR veri klasörü (tessdata) bulunamadı.");
            }
        }

        using var frame = new Mat();
        using var bgra = new Mat();
        var sonTarama = DateTime.MinValue;

        try
        {
            while (!token.IsCancellationRequested)
            {
                if (!capture.Read(frame) || frame.Empty())
                {
                    Thread.Sleep(30);
                    continue;
                }

                // Arayüze canlı kare gönder
                Cv2.CvtColor(frame, bgra, ColorConversionCodes.BGR2BGRA);
                var w = bgra.Width;
                var h = bgra.Height;
                var byteLen = w * h * 4;
                var buffer = new byte[byteLen];
                Marshal.Copy(bgra.Data, buffer, 0, byteLen);

                Dispatcher.UIThread.Post(() =>
                {
                    if (_bitmap is null || _bitmap.PixelSize.Width != w || _bitmap.PixelSize.Height != h)
                    {
                        _bitmap = new WriteableBitmap(
                            new PixelSize(w, h),
                            new Vector(96, 96),
                            PixelFormat.Bgra8888,
                            AlphaFormat.Opaque);
                        KameraImage.Source = _bitmap;
                    }

                    using var fb = _bitmap.Lock();
                    Marshal.Copy(buffer, 0, fb.Address, byteLen);
                    KameraImage.InvalidateVisual();
                });

                var simdi = DateTime.UtcNow;
                if (_mod == KameraTaramaModu.Barkod && (simdi - sonTarama).TotalMilliseconds >= 200)
                {
                    sonTarama = simdi;
                    var bgrLen = frame.Width * frame.Height * 3;
                    var bgrBytes = new byte[bgrLen];
                    Marshal.Copy(frame.Data, bgrBytes, 0, bgrLen);

                    var source = new RGBLuminanceSource(bgrBytes, frame.Width, frame.Height, RGBLuminanceSource.BitmapFormat.BGR24);
                    var result = barcodeReader.Decode(source);
                    if (result is not null && !string.IsNullOrWhiteSpace(result.Text))
                    {
                        OkunanBarkod = result.Text.Trim();
                        Dispatcher.UIThread.Post(() => Close(true));
                        break;
                    }
                }
                else if (_mod == KameraTaramaModu.KimlikMrz && ocrEngine is not null && (simdi - sonTarama).TotalMilliseconds >= 650)
                {
                    sonTarama = simdi;
                    var altBaslangic = (int)(frame.Height * 0.55);
                    var roi = new OpenCvSharp.Rect(0, altBaslangic, frame.Width, frame.Height - altBaslangic);
                    using var kirpilmis = new Mat(frame, roi);
                    using var gri = new Mat();
                    using var esik = new Mat();

                    Cv2.CvtColor(kirpilmis, gri, ColorConversionCodes.BGR2GRAY);
                    Cv2.Threshold(gri, esik, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

                    Cv2.ImEncode(".png", esik, out var pngBytes);
                    using var pix = Pix.LoadFromMemory(pngBytes);
                    using var page = ocrEngine.Process(pix, PageSegMode.Auto);
                    var metin = page.GetText();

                    var mrzSonuc = KimlikMrzAyristirici.Ayristir(metin);
                    if (mrzSonuc.Basarili && mrzSonuc.Veri is not null && !string.IsNullOrWhiteSpace(mrzSonuc.Veri.Ad))
                    {
                        OkunanMrz = mrzSonuc.Veri;
                        Dispatcher.UIThread.Post(() => Close(true));
                        break;
                    }
                }
                else if (_mod == KameraTaramaModu.KimlikOnYuz && ocrEngine is not null && (simdi - sonTarama).TotalMilliseconds >= 750)
                {
                    sonTarama = simdi;
                    var x0 = (int)(frame.Width * 0.25);
                    var y0 = (int)(frame.Height * 0.18);
                    var wRoi = (int)(frame.Width * 0.55);
                    var hRoi = (int)(frame.Height * 0.64);
                    var roi = new OpenCvSharp.Rect(x0, y0, wRoi, hRoi);

                    using var kirpilmis = new Mat(frame, roi);
                    using var gri = new Mat();
                    using var kontrast = new Mat();
                    using var esik = new Mat();

                    Cv2.CvtColor(kirpilmis, gri, ColorConversionCodes.BGR2GRAY);
                    using var clahe = Cv2.CreateCLAHE(2.5);
                    clahe.Apply(gri, kontrast);
                    Cv2.Threshold(kontrast, esik, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

                    Cv2.ImEncode(".png", esik, out var pngBytes);
                    using var pix = Pix.LoadFromMemory(pngBytes);
                    using var page = ocrEngine.Process(pix, PageSegMode.Auto);
                    var metin = page.GetText();

                    var onYuzSonuc = KimlikOnYuzAyristirici.Ayristir(metin);
                    if (onYuzSonuc.Basarili && onYuzSonuc.Veri is not null)
                    {
                        OkunanMrz = onYuzSonuc.Veri;
                        Dispatcher.UIThread.Post(() => Close(true));
                        break;
                    }
                }

                Thread.Sleep(25);
            }
        }
        finally
        {
            ocrEngine?.Dispose();
        }
    }

    private void Durdur()
    {
        _cts?.Cancel();
        try
        {
            _kameraTask?.Wait(500);
        }
        catch
        {
        }
        _cts?.Dispose();
        _cts = null;
    }

    private void Iptal_Click(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
