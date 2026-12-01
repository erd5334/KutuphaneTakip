using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public record AktarimOzeti(int EklenenSayisi, int AtlananSayisi);

public record PopulerKitapOzet(string KitapAdi, string Yazar, int OduncSayisi);
public record AktifUyeOzet(string AdSoyad, string UyeTipi, int OduncSayisi);

public record RaporOzeti(
    int ToplamOduncSayisi,
    int AktifOduncSayisi,
    int GecikenOduncSayisi,
    decimal ToplamOdenmemisCeza,
    IReadOnlyList<PopulerKitapOzet> EnCokOkunanKitaplar,
    IReadOnlyList<AktifUyeOzet> EnAktifUyeler);

public interface IRaporVeAktarimService
{
    Task<RaporOzeti> RaporOzetiGetirAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> KitaplarExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> UyelerExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> GecikenlerExcelDisaAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default);
    Task<ServiceResult<AktarimOzeti>> KitaplarExcelIceAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default);
    Task<ServiceResult<AktarimOzeti>> UyelerExcelIceAktarAsync(string dosyaYolu, CancellationToken cancellationToken = default);
}
