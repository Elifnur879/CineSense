using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using Xunit;

namespace CineSense.Tests;

public class ReviewServiceTests
{
    private static async Task<User> KullaniciOlustur(CineSenseDbContext db, string ad)
    {
        var sonuc = await new AuthService(db).KayitOl(ad, ad + "@ornek.com", "123456");
        return sonuc.Kullanici!;
    }

    [Fact]
    public async Task YorumEkle_DuyguSonucunuKaydetmeli()
    {
        using var vt = new TestVeritabani();
        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci("Olumsuz", 0.1f));

        var yorum = await servis.YorumEkle(kullanici.Id, 1, "Hiç beğenmedim");

        Assert.Equal("Olumsuz", yorum.DuyguEtiketi);
        Assert.Equal(0.1f, yorum.DuyguSkoru);
        Assert.Single(vt.Db.Reviews);
    }

    [Fact]
    public async Task YorumEkle_BosYorum_HataFirlatmali()
    {
        using var vt = new TestVeritabani();
        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci());

        await Assert.ThrowsAsync<ArgumentException>(
            () => servis.YorumEkle(kullanici.Id, 1, "   "));
    }

    [Fact]
    public async Task YorumEkle_CokUzunYorum_HataFirlatmali()
    {
        using var vt = new TestVeritabani();
        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci());

        await Assert.ThrowsAsync<ArgumentException>(
            () => servis.YorumEkle(kullanici.Id, 1, new string('a', 2001)));
    }

    [Fact]
    public async Task YorumSil_KendiYorumunuSilebilmeli()
    {
        using var vt = new TestVeritabani();
        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci());
        var yorum = await servis.YorumEkle(kullanici.Id, 1, "Güzel film");

        var silindi = await servis.YorumSil(yorum.Id, kullanici.Id);

        Assert.True(silindi);
        Assert.Empty(vt.Db.Reviews);
    }

    [Fact]
    public async Task YorumSil_BaskasininYorumunuSilememeli()
    {
        using var vt = new TestVeritabani();
        var sahibi = await KullaniciOlustur(vt.Db, "elif");
        var baskasi = await KullaniciOlustur(vt.Db, "ayse");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci());
        var yorum = await servis.YorumEkle(sahibi.Id, 1, "Güzel film");

        var silindi = await servis.YorumSil(yorum.Id, baskasi.Id);

        Assert.False(silindi);
        Assert.Single(vt.Db.Reviews);
    }

    [Fact]
    public async Task FilmYorumlari_SadeceIlgiliFilminYorumlariniGetirmeli()
    {
        using var vt = new TestVeritabani();
        var kullanici = await KullaniciOlustur(vt.Db, "elif");
        var servis = new ReviewService(vt.Db, new SahteDuyguAnalizci());
        await servis.YorumEkle(kullanici.Id, 1, "Birinci film, birinci yorum");
        await servis.YorumEkle(kullanici.Id, 1, "Birinci film, ikinci yorum");
        await servis.YorumEkle(kullanici.Id, 2, "İkinci film yorumu");

        var yorumlar = await servis.FilmYorumlari(1);

        Assert.Equal(2, yorumlar.Count);
        Assert.All(yorumlar, y => Assert.Equal(1, y.MovieId));
    }
}
