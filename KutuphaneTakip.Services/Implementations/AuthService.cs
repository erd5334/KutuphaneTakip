using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Core.Interfaces;
using KutuphaneTakip.Services.Common;
using KutuphaneTakip.Services.Interfaces;
using KutuphaneTakip.Services.Security;

namespace KutuphaneTakip.Services.Implementations;

public class AuthService : IAuthService
{
    private const string HatirlananKullaniciAnahtari = "HatirlananKullaniciId";
    private const string HatirlananTokenAnahtari = "HatirlananTokenHash";
    private readonly IUnitOfWork _unitOfWork;

    private record OturumKaydi(int KullaniciId, string Token);

    public AuthService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<Kullanici>> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(parola))
        {
            return ServiceResult<Kullanici>.Hata("Kullanıcı adı ve parola zorunludur.");
        }

        var temizAd = kullaniciAdi.Trim();
        var kullanici = await _unitOfWork.Kullanicilar
            .FirstOrDefaultAsync(k => k.KullaniciAdi == temizAd, cancellationToken);

        if (kullanici is null || !PasswordHasher.Dogrula(parola, kullanici.ParolaHash, kullanici.ParolaSalt))
        {
            return ServiceResult<Kullanici>.Hata("Kullanıcı adı veya parola hatalı.");
        }

        kullanici.SonGirisTarihi = DateTime.UtcNow;
        _unitOfWork.Kullanicilar.Update(kullanici);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Kullanici>.Ok(kullanici, $"Hoş geldiniz, {kullanici.AdSoyad}.");
    }

    public async Task<ServiceResult<Kullanici>> KullaniciOlusturAsync(string kullaniciAdi, string parola, string adSoyad, KullaniciRol rol, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(parola) || string.IsNullOrWhiteSpace(adSoyad))
        {
            return ServiceResult<Kullanici>.Hata("Kullanıcı adı, ad soyad ve parola boş olamaz.");
        }

        if (parola.Length < 6)
        {
            return ServiceResult<Kullanici>.Hata("Parola en az 6 karakter olmalıdır.");
        }

        var temizAd = kullaniciAdi.Trim();
        var mevcut = await _unitOfWork.Kullanicilar.AnyAsync(k => k.KullaniciAdi == temizAd, cancellationToken);
        if (mevcut)
        {
            return ServiceResult<Kullanici>.Hata("Bu kullanıcı adı zaten kullanımda.");
        }

        var (hash, salt) = PasswordHasher.HashOlustur(parola);
        var yeni = new Kullanici
        {
            KullaniciAdi = temizAd,
            ParolaHash = hash,
            ParolaSalt = salt,
            AdSoyad = adSoyad.Trim(),
            Rol = rol
        };

        await _unitOfWork.Kullanicilar.AddAsync(yeni, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<Kullanici>.Ok(yeni, "Kullanıcı oluşturuldu.");
    }

    public async Task VarsayilanAdminOlusturAsync(CancellationToken cancellationToken = default)
    {
        var kullaniciSayisi = await _unitOfWork.Kullanicilar.CountAsync(cancellationToken: cancellationToken);
        if (kullaniciSayisi > 0)
        {
            return;
        }

        await KullaniciOlusturAsync("admin", "Admin123!", "Sistem Yöneticisi", KullaniciRol.Admin, cancellationToken);
    }

    public async Task<ServiceResult<Kullanici>> TokenIleGirisYapAsync(string oturumDosyaYolu, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(oturumDosyaYolu))
        {
            return ServiceResult<Kullanici>.Hata("Kayıtlı oturum yok.");
        }

        try
        {
            var json = await File.ReadAllTextAsync(oturumDosyaYolu, cancellationToken);
            var kayit = JsonSerializer.Deserialize<OturumKaydi>(json);
            if (kayit is null || string.IsNullOrWhiteSpace(kayit.Token))
            {
                return ServiceResult<Kullanici>.Hata("Geçersiz oturum dosyası.");
            }

            var idAyar = await _unitOfWork.Ayarlar.FirstOrDefaultAsync(a => a.Anahtar == HatirlananKullaniciAnahtari, cancellationToken);
            var hashAyar = await _unitOfWork.Ayarlar.FirstOrDefaultAsync(a => a.Anahtar == HatirlananTokenAnahtari, cancellationToken);

            if (idAyar is null || hashAyar is null ||
                !int.TryParse(idAyar.Deger, out var kayitliId) ||
                kayitliId != kayit.KullaniciId ||
                string.IsNullOrWhiteSpace(hashAyar.Deger))
            {
                return ServiceResult<Kullanici>.Hata("Oturum süresi dolmuş.");
            }

            var gelenHash = SHA256.HashData(Encoding.UTF8.GetBytes(kayit.Token));
            var beklenenHash = Convert.FromBase64String(hashAyar.Deger);
            if (!CryptographicOperations.FixedTimeEquals(gelenHash, beklenenHash))
            {
                return ServiceResult<Kullanici>.Hata("Oturum doğrulanamadı.");
            }

            var kullanici = await _unitOfWork.Kullanicilar.GetByIdAsync(kayit.KullaniciId, cancellationToken);
            if (kullanici is null)
            {
                return ServiceResult<Kullanici>.Hata("Kullanıcı bulunamadı.");
            }

            kullanici.SonGirisTarihi = DateTime.UtcNow;
            _unitOfWork.Kullanicilar.Update(kullanici);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Kullanici>.Ok(kullanici, $"Tekrar hoş geldiniz, {kullanici.AdSoyad}.");
        }
        catch
        {
            return ServiceResult<Kullanici>.Hata("Oturum okunamadı.");
        }
    }

    public async Task OturumuHatirlaAsync(int kullaniciId, string oturumDosyaYolu, CancellationToken cancellationToken = default)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        await AyarYazAsync(HatirlananKullaniciAnahtari, kullaniciId.ToString(), cancellationToken);
        await AyarYazAsync(HatirlananTokenAnahtari, tokenHash, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var klasor = Path.GetDirectoryName(oturumDosyaYolu);
        if (!string.IsNullOrWhiteSpace(klasor))
        {
            Directory.CreateDirectory(klasor);
        }

        var json = JsonSerializer.Serialize(new OturumKaydi(kullaniciId, token));
        await File.WriteAllTextAsync(oturumDosyaYolu, json, cancellationToken);
    }

    public async Task OturumuUnutAsync(string oturumDosyaYolu, CancellationToken cancellationToken = default)
    {
        if (File.Exists(oturumDosyaYolu))
        {
            File.Delete(oturumDosyaYolu);
        }

        await AyarYazAsync(HatirlananTokenAnahtari, string.Empty, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task<IReadOnlyList<Kullanici>> TumKullanicilariGetirAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Kullanicilar.GetAllAsync(true, cancellationToken);

    public async Task<ServiceResult> ParolaSifirlaAsync(int kullaniciId, string yeniParola, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(yeniParola) || yeniParola.Length < 6)
        {
            return ServiceResult.Hata("Yeni parola en az 6 karakter olmalıdır.");
        }

        var kullanici = await _unitOfWork.Kullanicilar.GetByIdAsync(kullaniciId, cancellationToken);
        if (kullanici is null)
        {
            return ServiceResult.Hata("Kullanıcı bulunamadı.");
        }

        var (hash, salt) = PasswordHasher.HashOlustur(yeniParola);
        kullanici.ParolaHash = hash;
        kullanici.ParolaSalt = salt;
        _unitOfWork.Kullanicilar.Update(kullanici);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok($"'{kullanici.KullaniciAdi}' kullanıcısının parolası güncellendi.");
    }

    public async Task<ServiceResult> KullaniciSilAsync(int kullaniciId, int aktifKullaniciId, CancellationToken cancellationToken = default)
    {
        if (kullaniciId == aktifKullaniciId)
        {
            return ServiceResult.Hata("Kendi aktif hesabınızı silemezsiniz.");
        }

        var kullanici = await _unitOfWork.Kullanicilar.GetByIdAsync(kullaniciId, cancellationToken);
        if (kullanici is null)
        {
            return ServiceResult.Hata("Kullanıcı bulunamadı.");
        }

        _unitOfWork.Kullanicilar.SoftDelete(kullanici);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok($"'{kullanici.KullaniciAdi}' pasife alındı.");
    }

    private async Task AyarYazAsync(string anahtar, string deger, CancellationToken cancellationToken)
    {
        var ayar = await _unitOfWork.Ayarlar.FirstOrDefaultAsync(a => a.Anahtar == anahtar, cancellationToken);
        if (ayar is null)
        {
            await _unitOfWork.Ayarlar.AddAsync(new Ayar { Anahtar = anahtar, Deger = deger }, cancellationToken);
        }
        else
        {
            ayar.Deger = deger;
            _unitOfWork.Ayarlar.Update(ayar);
        }
    }
}
