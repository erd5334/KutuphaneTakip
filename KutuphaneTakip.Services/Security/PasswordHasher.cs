using System.Security.Cryptography;

namespace KutuphaneTakip.Services.Security;

/// <summary>
/// PBKDF2-SHA256 tabanlı güvenli parola özetleme ve doğrulama yardımcısı.
/// </summary>
public static class PasswordHasher
{
    private const int SaltBoyutu = 16;
    private const int HashBoyutu = 32;
    private const int Iterasyon = 100_000;

    public static (string Hash, string Salt) HashOlustur(string parola)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parola);

        var saltBytes = RandomNumberGenerator.GetBytes(SaltBoyutu);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            parola,
            saltBytes,
            Iterasyon,
            HashAlgorithmName.SHA256,
            HashBoyutu);

        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    public static bool Dogrula(string parola, string kayitliHash, string kayitliSalt)
    {
        if (string.IsNullOrWhiteSpace(parola) ||
            string.IsNullOrWhiteSpace(kayitliHash) ||
            string.IsNullOrWhiteSpace(kayitliSalt))
        {
            return false;
        }

        var saltBytes = Convert.FromBase64String(kayitliSalt);
        var beklenenHash = Convert.FromBase64String(kayitliHash);
        var uretilenHash = Rfc2898DeriveBytes.Pbkdf2(
            parola,
            saltBytes,
            Iterasyon,
            HashAlgorithmName.SHA256,
            beklenenHash.Length);

        return CryptographicOperations.FixedTimeEquals(uretilenHash, beklenenHash);
    }
}
