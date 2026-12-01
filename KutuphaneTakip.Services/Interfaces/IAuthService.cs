using KutuphaneTakip.Core.Entities;
using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<Kullanici>> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken cancellationToken = default);
    Task<ServiceResult<Kullanici>> KullaniciOlusturAsync(string kullaniciAdi, string parola, string adSoyad, KullaniciRol rol, CancellationToken cancellationToken = default);
    Task VarsayilanAdminOlusturAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<Kullanici>> TokenIleGirisYapAsync(string oturumDosyaYolu, CancellationToken cancellationToken = default);
    Task OturumuHatirlaAsync(int kullaniciId, string oturumDosyaYolu, CancellationToken cancellationToken = default);
    Task OturumuUnutAsync(string oturumDosyaYolu, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Kullanici>> TumKullanicilariGetirAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult> ParolaSifirlaAsync(int kullaniciId, string yeniParola, CancellationToken cancellationToken = default);
    Task<ServiceResult> KullaniciSilAsync(int kullaniciId, int aktifKullaniciId, CancellationToken cancellationToken = default);
}
