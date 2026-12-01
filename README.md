# Kütüphane Takip

Okullar, dernekler ve genel kütüphaneler için geliştirilmiş; **Windows, macOS ve Linux** uyumlu modern kütüphane yönetim sistemi.

## Teknoloji Yığını
- **.NET 8** & **C# 12**
- **Avalonia UI** (`Fluent2Theme`, Light/Dark tema, `CommunityToolkit.Mvvm`)
- **Entity Framework Core 8** (SQLite + PostgreSQL desteği)
- **Microsoft.Playwright** (Milli Kütüphane Kâşif gerçek tarayıcı oturumu ile ISBN sorgulama)
- **ClosedXML** (Excel `.xlsx` içe/dışa aktarım)
- **QuestPDF** (A4 Code-39 barkod etiketi PDF çıktısı)
- **OpenCvSharp4 + ZXing.Net + Tesseract** (Canlı kamera ile ISBN barkodu ve T.C. Kimlik Ön Yüz / Arka Yüz MRZ okuma)
- **xUnit** (Otomatik birim ve entegrasyon testleri)

## Mimari
Proje kuralları ve katman sorumlulukları [PROJE_ANAYASASI.md](PROJE_ANAYASASI.md) dosyasında tanımlanmıştır.

## Çalıştırma
```bash
dotnet build KutuphaneTakip.slnx
dotnet test KutuphaneTakip.slnx --filter Category!=Live
dotnet run --project KutuphaneTakip.UI
```
Varsayılan ilk yönetici girişi: `admin` / `Admin123!`
