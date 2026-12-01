using KutuphaneTakip.Services.Common;

namespace KutuphaneTakip.Services.Interfaces;

public record IsbnKitapBilgisi(
    string ISBN,
    string Ad,
    string Yazar,
    string? YayinEvi,
    int? BasimYili,
    int? SayfaSayisi,
    string? Kategori,
    string? KapakYolu,
    string Kaynak);

public record IsbnCokluSonuc(
    IsbnKitapBilgisi? Kasif,
    IsbnKitapBilgisi? Dr,
    IsbnKitapBilgisi? Yedek);

public interface IIsbnBilgiService
{
    Task<ServiceResult<IsbnKitapBilgisi>> IsbnIleGetirAsync(string isbn, CancellationToken cancellationToken = default);
    Task<ServiceResult<IsbnCokluSonuc>> IsbnCokluSorgulaAsync(string isbn, CancellationToken cancellationToken = default);
}
