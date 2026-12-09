using CineSense.Core.Entities;
using CineSense.Data.Services;
using Xunit;

namespace CineSense.Tests;

// Kişi 3 - İzleme listesi servisi testleri
public class WatchlistServiceTests : IDisposable
{
    private readonly TestVeritabani _vt = new();

    public void Dispose() => _vt.Dispose();

    private async Task<(User Kullanici, Movie Film1, Movie Film2)> VeriOlustur()
    {
        var kullanici = new User { KullaniciAdi = "izleyici", Email = "izleyici@ornek.com", SifreHash = "x" };
        var film1 = new Movie { Title = "Birinci Film", Type = "Film" };
        var film2 = new Movie { Title = "İkinci Dizi", Type = "Dizi" };

        _vt.Db.Users.Add(kullanici);
        _vt.Db.Movies.AddRange(film1, film2);
        await _vt.Db.SaveChangesAsync();

        return (kullanici, film1, film2);
    }

    [Fact]
    public async Task Ekle_YapimiListeyeEklemeli()
    {
        var (kullanici, film1, _) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);

        bool sonuc = await servis.EkleAsync(kullanici.Id, film1.Id);

        Assert.True(sonuc);
        Assert.True(await servis.ListedeMiAsync(kullanici.Id, film1.Id));
        Assert.Single(_vt.Db.WatchlistItems);
    }

    [Fact]
    public async Task Ekle_AyniYapimIkiKezEklenmemeli()
    {
        var (kullanici, film1, _) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);

        await servis.EkleAsync(kullanici.Id, film1.Id);
        bool ikinci = await servis.EkleAsync(kullanici.Id, film1.Id);

        Assert.True(ikinci);
        Assert.Single(_vt.Db.WatchlistItems);
    }

    [Fact]
    public async Task Ekle_OlmayanYapimIcinFalseDonmeli()
    {
        var (kullanici, _, _) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);

        Assert.False(await servis.EkleAsync(kullanici.Id, 12345));
        Assert.Empty(_vt.Db.WatchlistItems);
    }

    [Fact]
    public async Task Cikar_YapimiListedenCikarmali()
    {
        var (kullanici, film1, _) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);
        await servis.EkleAsync(kullanici.Id, film1.Id);

        Assert.True(await servis.CikarAsync(kullanici.Id, film1.Id));
        Assert.False(await servis.ListedeMiAsync(kullanici.Id, film1.Id));
        Assert.False(await servis.CikarAsync(kullanici.Id, film1.Id));
    }

    [Fact]
    public async Task Cikar_BaskasininListesineDokunmamali()
    {
        var (kullanici, film1, _) = await VeriOlustur();
        var baskasi = new User { KullaniciAdi = "baskasi", Email = "baskasi@ornek.com", SifreHash = "x" };
        _vt.Db.Users.Add(baskasi);
        await _vt.Db.SaveChangesAsync();

        var servis = new WatchlistService(_vt.Db);
        await servis.EkleAsync(kullanici.Id, film1.Id);

        Assert.False(await servis.CikarAsync(baskasi.Id, film1.Id));
        Assert.True(await servis.ListedeMiAsync(kullanici.Id, film1.Id));
    }

    [Fact]
    public async Task IzlendiIsaretle_DurumuGuncellemeli()
    {
        var (kullanici, film1, film2) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);
        await servis.EkleAsync(kullanici.Id, film1.Id);

        Assert.True(await servis.IzlendiIsaretleAsync(kullanici.Id, film1.Id, true));
        Assert.False(await servis.IzlendiIsaretleAsync(kullanici.Id, film2.Id, true));

        var liste = await servis.ListeleAsync(kullanici.Id);
        Assert.True(Assert.Single(liste).Izlendi);
    }

    [Fact]
    public async Task Listele_YapimBilgisiyleVeIzlenmeyenlerOnceGelmeli()
    {
        var (kullanici, film1, film2) = await VeriOlustur();
        var servis = new WatchlistService(_vt.Db);

        await servis.EkleAsync(kullanici.Id, film1.Id);
        await servis.EkleAsync(kullanici.Id, film2.Id);
        await servis.IzlendiIsaretleAsync(kullanici.Id, film1.Id, true);

        var liste = await servis.ListeleAsync(kullanici.Id);

        Assert.Equal(2, liste.Count);
        Assert.Equal(film2.Id, liste[0].MovieId);   // izlenmemiş olan önce
        Assert.NotNull(liste[0].Movie);
        Assert.Equal("İkinci Dizi", liste[0].Movie!.Title);
    }
}
