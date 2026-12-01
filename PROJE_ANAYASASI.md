# Kütüphane Takip — Proje Anayasası

Bu doküman, projemizin **tek doğruluk kaynağıdır**. Yeni bir özellik eklerken, tasarım kararı alırken veya kod yazarken kararsız kaldığımız her noktada önce bu anayasaya bakarız.

---

## 1. Vizyon ve Kapsam
* **Ana Hedef:** Okul kütüphaneleri başta olmak üzere; belediye, dernek, kurs ve kurumsal kütüphanelerde de sorunsuz çalışabilen, geniş çaplı, modern ve hızlı bir kütüphane yönetim sistemi geliştirmek.
* **Platform Hedefi:** **Windows, macOS ve Linux** üzerinde tek kod tabanıyla yerel (native) masaüstü uygulaması olarak çalışmak.
* **Üye Esnekliği:** Sistem yalnızca öğrencilere bağlı değildir. Esnek bir **Üye Tipi (`UyeTipi`)** yapısına sahiptir:
  * `Ogrenci` (Öğrenci No, Sınıf/Şube alanları aktif)
  * `Ogretmen` (Branş/Birim bilgisi opsiyonel)
  * `GenelUye` (Okul dışı kütüphane üyeleri)
  * `Personel` (Kurum içi çalışanlar)

---

## 2. Teknoloji Yığını
* **Çatı & Dil:** .NET 8, C# 12
* **Arayüz (UI):** Avalonia UI + MVVM (`CommunityToolkit.Mvvm`)
* **Veritabanı & ORM:** Entity Framework Core (Varsayılan: **SQLite** yerel dosya; Çoklu bilgisayar/sunucu modu için: **PostgreSQL** desteği)
* **Bağımlılık Yönetimi (DI):** `Microsoft.Extensions.DependencyInjection`
* **Loglama:** NLog / Serilog
* **Test:** `xUnit` + `Moq` / In-Memory SQLite

---

## 3. Kurallar Tablosu

| Alan | ✅ MUTLAKA OLMALI (Yapılacaklar) | ❌ KESİNLİKLE OLMAMALI (Yapılmayacaklar) |
| :--- | :--- | :--- |
| **Mimari & Kod** | • Katmanlı yapı: `Core`, `Data`, `Services`, `UI`, `Tests`<br>• Bağımlılıkların sadece arayüzler (`Interface`) ve DI üzerinden çözülmesi<br>• Her kritik iş kuralı için birim testi (`xUnit`)<br>• Tüm I/O, veritabanı ve ağ işlemlerinin `async/await` olması | • Windows'a özel API/kütüphane (`System.Windows`, `Win32`, `Registry`, `MessageBox` vb.)<br>• ViewModel veya code-behind (`.axaml.cs`) içinde doğrudan SQL/EF Core kodu<br>• Tek bir dosyada yüzlerce satır spagetti kod, tekrar eden mantık |
| **Veritabanı & Güvenlik** | • `Id` (Primary/Foreign Key) tabanlı ilişkiler<br>• `ISBN`, `TcKimlik`, `OgrenciNo` (varsa) ve `KullaniciAdi` için benzersiz (Unique) indeksler<br>• Silme işlemlerinde **Soft Delete** (`AktifMi = false`) — geçmiş ödünç kayıtları asla kopmamalı<br>• Parolaların güçlü hash algoritması (`PBKDF2` / `BCrypt`) ile saklanması<br>• Tek tıkla veritabanı yedekleme & geri yükleme | • Düz metin (plain-text) parola saklama<br>• `config.json` veya ayar dosyalarında açık parola tutma<br>• Geçmiş ödünç kaydı olan kitap veya üyeyi veritabanından fiziksel olarak silme<br>• `ISBN` veya `TC` gibi değişebilir metin alanlarını Foreign Key yapma |
| **İş Kuralları** | • Ödünçte otomatik stok/kopya kontrolü (müsait kopya yoksa ödünç verilmez)<br>• Üye tipine veya genel ayara göre maksimum kitap limiti ve ödünç süresi<br>• Süre uzatma (temdit) ve otomatik gecikme bedeli hesaplama<br>• Geciken kitabı veya ödenmemiş cezası olan üyeye yeni ödünçte uyarı/engel<br>• **ISBN ile otomatik kitap bilgisi ve kapak görseli çekme** (**1. Öncelik: Milli Kütüphane Kâşif** gerçek tarayıcı oturumu ile; yedekler: D&amp;R / OpenLibrary / Google Books) + yerel önbellek (`covers/`)<br>• Kuralların (ödünç süresi, günlük ceza, maksimum kitap) **Ayarlar**'dan yönetilmesi | • Aynı kitabın aynı üyeye stok dışı veya mükerrer verilmesi<br>• İş kurallarının kod içine sabit (hardcoded) gömülmesi<br>• İnternet yokken ISBN servisi yüzünden uygulamanın kilitlenmesi (hata toleransı şart) |
| **Kullanılabilirlik (UX)** | • **Barkod/Klavye Odaklı Hızlı Akış:** Fareye dokunmadan barkod okutup `Enter` ile ödünç/iade alabilme<br>• Anlık arama (yazarken filtreleme) ve net durum rozetleri (`Müsait`, `Ödünçte`, `Gecikmiş`)<br>• Sağ altta şık bildirimler (Toast/Snackbar)<br>• Excel / CSV ile toplu üye ve kitap içe/dışa aktarma | • Basit bir işlem için 3-4 ayrı pencere açtırmak<br>• Kullanıcıya ham teknik hata (`NullReferenceException` vb.) göstermek<br>• Uzun işlemlerde arayüzü dondurmak |
| **Tasarım (UI)** | • Sol tarafta daraltılabilir **Sidebar Menü** + üstte hızlı erişim<br>• **Açık (Light) ve Koyu (Dark) Tema** desteği<br>• Dashboard'da özet kartlar (Toplam Kitap, Aktif Ödünç, Gecikenler, Bugünkü İadeler)<br>• Kitaplarda kapak görseli önizlemesi ve tablo/kart görünümü<br>• Pencere boyutuna duyarlı (responsive) yerleşim | • Göz yoran karmaşık renk paletleri<br>• Ekran küçüldüğünde taşan veya kaybolan butonlar<br>• Tutarsız font, boşluk ve hizalama |

---

## 4. Katman Sorumlulukları
1. **`KutuphaneTakip.Core`**: Entity modelleri (`Kitap`, `Uye`, `Odunc`, `Ceza`, `Kullanici`, `Ayar`, `Rezervasyon`), Enum'lar (`UyeTipi`, `KitapDurum`, `OduncDurum`, `KullaniciRol`) ve Repository/UnitOfWork arayüzleri. Hiçbir dış kütüphaneye bağımlılığı yoktur.
2. **`KutuphaneTakip.Data`**: `KutuphaneDbContext`, Fluent API yapılandırmaları, Migration'lar, `Repository<T>` ve `UnitOfWork`. SQLite ve PostgreSQL sağlayıcılarını destekler.
3. **`KutuphaneTakip.Services`**: Tüm iş kuralları, doğrulamalar, parola hash'leme, ISBN/kapak çekme servisi, Excel/CSV/PDF raporlama ve yedekleme servisleri.
4. **`KutuphaneTakip.UI`**: Avalonia UI görünümleri (`.axaml`), ViewModel'ler, DI kurulumu, tema ve navigasyon yönetimi.
5. **`KutuphaneTakip.Tests`**: Servis ve iş kurallarının birim ve entegrasyon testleri.

---

## 5. Git & Versiyonlama Kuralları
* Proje **private** GitHub deposunda tutulur.
* `bin/`, `obj/`, `.vs/`, yerel `*.db` dosyaları ve `covers/` önbelleği `.gitignore` ile hariç tutulur.
* Her aşama tamamlandığında derleme + testler çalıştırılır, ardından açıklayıcı bir commit mesajıyla GitHub'a `push` edilir.
