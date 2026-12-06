namespace CineSense.Core.Services;

public interface IAuthService
{
    Task<AuthSonucu> KayitOl(string kullaniciAdi, string email, string sifre);
    Task<AuthSonucu> GirisYap(string email, string sifre);
}
