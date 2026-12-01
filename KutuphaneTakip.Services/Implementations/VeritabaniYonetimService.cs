using KutuphaneTakip.Core.Enums;
using KutuphaneTakip.Data.Context;
using KutuphaneTakip.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace KutuphaneTakip.Services.Interfaces;

public interface IVeritabaniYonetimService
{
    Task<ServiceResult> VeritabaniniSifirlaAsync(bool personelleriKoru = true, CancellationToken cancellationToken = default);
}

public class VeritabaniYonetimService : IVeritabaniYonetimService
{
    private readonly KutuphaneDbContext _context;

    public VeritabaniYonetimService(KutuphaneDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult> VeritabaniniSifirlaAsync(bool personelleriKoru = true, CancellationToken cancellationToken = default)
    {
        await _context.Cezalar.ExecuteDeleteAsync(cancellationToken);
        await _context.Rezervasyonlar.ExecuteDeleteAsync(cancellationToken);
        await _context.Oduncler.ExecuteDeleteAsync(cancellationToken);
        await _context.Kitaplar.ExecuteDeleteAsync(cancellationToken);
        await _context.Uyeler.ExecuteDeleteAsync(cancellationToken);

        if (!personelleriKoru)
        {
            await _context.Kullanicilar
                .Where(k => k.Rol != KullaniciRol.Admin)
                .ExecuteDeleteAsync(cancellationToken);
        }

        return ServiceResult.Ok("Tüm kitap, üye, ödünç, ceza ve rezervasyon kayıtları sıfırlandı.");
    }
}
