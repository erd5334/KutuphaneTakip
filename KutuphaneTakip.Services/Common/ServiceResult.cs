namespace KutuphaneTakip.Services.Common;

/// <summary>
/// Servis işlemlerinin başarılı/hatalı durumunu ve kullanıcı dostu mesajını taşır.
/// </summary>
public class ServiceResult
{
    public bool Basarili { get; init; }
    public string Mesaj { get; init; } = string.Empty;

    public static ServiceResult Ok(string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Mesaj = mesaj };

    public static ServiceResult Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}

/// <summary>
/// Veri döndüren servis işlemleri için jenerik sonuç sınıfı.
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Veri { get; init; }

    public static ServiceResult<T> Ok(T veri, string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    public new static ServiceResult<T> Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}
