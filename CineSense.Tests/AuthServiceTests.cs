using CineSense.Data.Services;
using Xunit;

namespace CineSense.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task KayitOl_GecerliBilgiler_BasariliOlmali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);

        var sonuc = await servis.KayitOl("elif", "elif@ornek.com", "123456");

        Assert.True(sonuc.Basarili);
        Assert.Equal("elif", sonuc.Kullanici!.KullaniciAdi);
    }

    [Fact]
    public async Task KayitOl_SifreDuzMetinOlarakSaklanmamali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);

        var sonuc = await servis.KayitOl("elif", "elif@ornek.com", "123456");

        Assert.NotEqual("123456", sonuc.Kullanici!.SifreHash);
        Assert.False(string.IsNullOrEmpty(sonuc.Kullanici.SifreHash));
    }

    [Fact]
    public async Task KayitOl_AyniEpostaIkinciKez_BasarisizOlmali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);
        await servis.KayitOl("elif", "elif@ornek.com", "123456");

        var sonuc = await servis.KayitOl("baska", "elif@ornek.com", "654321");

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task KayitOl_KisaSifre_BasarisizOlmali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);

        var sonuc = await servis.KayitOl("elif", "elif@ornek.com", "12345");

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task GirisYap_DogruSifre_BasariliOlmali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);
        await servis.KayitOl("elif", "elif@ornek.com", "123456");

        var sonuc = await servis.GirisYap("elif@ornek.com", "123456");

        Assert.True(sonuc.Basarili);
    }

    [Fact]
    public async Task GirisYap_YanlisSifre_BasarisizOlmali()
    {
        using var vt = new TestVeritabani();
        var servis = new AuthService(vt.Db);
        await servis.KayitOl("elif", "elif@ornek.com", "123456");

        var sonuc = await servis.GirisYap("elif@ornek.com", "yanlis-sifre");

        Assert.False(sonuc.Basarili);
    }
}
