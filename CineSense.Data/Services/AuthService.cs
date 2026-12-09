
using CineSense.Core.Entities;
using CineSense.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services;

public class AuthService : IAuthService
{
    private readonly CineSenseDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(CineSenseDbContext db)
    {
        _db = db;
    }

    public async Task<AuthSonucu> KayitOl(string kullaniciAdi, string email, string sifre)
    {
        kullaniciAdi = kullaniciAdi.Trim();
        email = email.Trim().ToLowerInvariant();

        // Kayıt bilgilerinin kontrolü
        if (kullaniciAdi.Length < 3)
            return new(false, "Kullanıcı adı en az 3 karakter olmalı.", null);
        if (!email.Contains('@'))
            return new(false, "Geçerli bir e-posta gir.", null);
        if (sifre.Length < 6)
            return new(false, "Şifre en az 6 karakter olmalı.", null);

        // Aynı e-posta veya kullanıcı adıyla tekrar kayıt olunmasın
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return new(false, "Bu e-posta zaten kayıtlı.", null);
        if (await _db.Users.AnyAsync(u => u.KullaniciAdi == kullaniciAdi))
            return new(false, "Bu kullanıcı adı alınmış.", null);

        var user = new User { KullaniciAdi = kullaniciAdi, Email = email };

        // Şifreyi açık şekilde veritabanında tutmamak için
        user.SifreHash = _hasher.HashPassword(user, sifre);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return new(true, null, user);
    }

    public async Task<AuthSonucu> GirisYap(string email, string sifre)
    {
        email = email.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null)
            return new(false, "E-posta veya şifre hatalı.", null);

        // Girilen şifreyi kayıtlı hash ile doğrula
        var sonuc = _hasher.VerifyHashedPassword(user, user.SifreHash, sifre);
        if (sonuc == PasswordVerificationResult.Failed)
            return new(false, "E-posta veya şifre hatalı.", null);

        return new(true, null, user);
    }
}
