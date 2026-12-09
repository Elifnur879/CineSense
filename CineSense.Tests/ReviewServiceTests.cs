using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using Xunit;

namespace CineSense.Tests;

public class ReviewServiceTests
{
    private static async Task<User> KullaniciOlustur(
        CineSenseDbContext db, string ad)
    {
        var sonuc = await new AuthService(db)
            .KayitOl(ad, ad + "@ornek.com", "123456");

        return sonuc.Kullanici!;
    }

    // Yorum ekleyebilmek için veritabanında film olması gerekiyor
    private static async Task<Movie> FilmOlustur(
        CineSenseDbContext db, string baslik)
    {
        var film = new Movie
        {
            Title = baslik
        };

        db.Movies.Add(film);
        await db.SaveChangesAsync();

        return film;
    }

    [Fact]
    public async Task YorumEkle_DuyguSonucunuKaydetmeli()
    {
        using var vt = new TestVeritabani();

        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var film = await FilmOlustur(vt.Db, "Test Filmi");

        // Modelden bağımsız test edebilmek için sabit duygu sonucu
        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci("Olumsuz", 0.1f));

        var yorum = await servis.YorumEkle(
            kullanici.Id, film.Id, "Hiç beğenmedim");

        Assert.Equal("Olumsuz", yorum.DuyguEtiketi);
        Assert.Equal(0.1f, yorum.DuyguSkoru);
        Assert.Single(vt.Db.Reviews);
    }

    [Fact]
    public async Task YorumEkle_BosYorum_HataFirlatmali()
    {
        using var vt = new TestVeritabani();

        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var film = await FilmOlustur(vt.Db, "Test Filmi");

        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci());

        await Assert.ThrowsAsync<ArgumentException>(
            () => servis.YorumEkle(kullanici.Id, film.Id, "   "));
    }

    [Fact]
    public async Task YorumEkle_CokUzunYorum_HataFirlatmali()
    {
        using var vt = new TestVeritabani();

        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var film = await FilmOlustur(vt.Db, "Test Filmi");

        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci());

        await Assert.ThrowsAsync<ArgumentException>(
            () => servis.YorumEkle(
                kullanici.Id, film.Id, new string('a', 2001)));
    }

    [Fact]
    public async Task YorumSil_KendiYorumunuSilebilmeli()
    {
        using var vt = new TestVeritabani();

        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var film = await FilmOlustur(vt.Db, "Test Filmi");

        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci());

        var yorum = await servis.YorumEkle(
            kullanici.Id, film.Id, "Güzel film");

        var silindi = await servis.YorumSil(
            yorum.Id, kullanici.Id);

        Assert.True(silindi);
        Assert.Empty(vt.Db.Reviews);
    }

    [Fact]
    public async Task YorumSil_BaskasininYorumunuSilememeli()
    {
        using var vt = new TestVeritabani();

        var sahibi = await KullaniciOlustur(vt.Db, "elif");
        var baskasi = await KullaniciOlustur(vt.Db, "ayse");
        var film = await FilmOlustur(vt.Db, "Test Filmi");

        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci());

        var yorum = await servis.YorumEkle(
            sahibi.Id, film.Id, "Güzel film");

        var silindi = await servis.YorumSil(
            yorum.Id, baskasi.Id);

        Assert.False(silindi);
        Assert.Single(vt.Db.Reviews);
    }

    [Fact]
    public async Task FilmYorumlari_SadeceIlgiliFilminYorumlariniGetirmeli()
    {
        using var vt = new TestVeritabani();

        var kullanici = await KullaniciOlustur(vt.Db, "elif");

        var film1 = await FilmOlustur(vt.Db, "Birinci Film");
        var film2 = await FilmOlustur(vt.Db, "İkinci Film");

        var servis = new ReviewService(
            vt.Db, new SahteDuyguAnalizci());

        await servis.YorumEkle(
            kullanici.Id, film1.Id, "Birinci film, birinci yorum");

        await servis.YorumEkle(
            kullanici.Id, film1.Id, "Birinci film, ikinci yorum");

        await servis.YorumEkle(
            kullanici.Id, film2.Id, "İkinci film yorumu");

        var yorumlar = await servis.FilmYorumlari(film1.Id);

        Assert.Equal(2, yorumlar.Count);

        Assert.All(yorumlar,
            y => Assert.Equal(film1.Id, y.MovieId));
    }
}
