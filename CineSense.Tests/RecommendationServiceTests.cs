using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using CineSense.ML.Oneri;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CineSense.Tests;

// Kişi 3 - Öneri servisi entegrasyon testleri (bellek içi SQLite)
public class RecommendationServiceTests : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private readonly string _modelYolu =
        Path.Combine(Path.GetTempPath(), $"oneri-servis-test-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        _vt.Dispose();
        if (File.Exists(_modelYolu)) File.Delete(_modelYolu);
    }

    private RecommendationService ServisOlustur()
    {
        var ayarlar = new OneriAyarlari
        {
            ModelYolu = _modelYolu,
            MovieLensPuanYolu = null, // testlerde sadece veritabanı verisi kullanılır
            Model = OneriTestVerisi.TestAyarlari()
        };

        return new RecommendationService(_vt.Db, new OneriModelDeposu(ayarlar), ayarlar);
    }

    private async Task<User> KullaniciEkle(string ad)
    {
        var kullanici = new User { KullaniciAdi = ad, Email = ad + "@ornek.com", SifreHash = "x" };
        _vt.Db.Users.Add(kullanici);
        await _vt.Db.SaveChangesAsync();
        return kullanici;
    }

    // 20 film (1-10 "A", 11-20 "B") ve 20 kullanıcıdan oluşan tutarlı veri seti.
    // Dönüş: test verisindeki yapım numarası → veritabanındaki Movie.Id
    private async Task<Dictionary<int, int>> OrnekVeriYukle()
    {
        var filmler = new Dictionary<int, Movie>();
        foreach (int no in OneriTestVerisi.TumYapimlar)
        {
            var film = new Movie { Title = $"Film {no}", Type = "Film" };
            filmler[no] = film;
            _vt.Db.Movies.Add(film);
        }

        var kullanicilar = new Dictionary<int, User>();
        for (int k = 1; k <= 20; k++)
        {
            var kullanici = new User { KullaniciAdi = $"k{k}", Email = $"k{k}@ornek.com", SifreHash = "x" };
            kullanicilar[k] = kullanici;
            _vt.Db.Users.Add(kullanici);
        }

        await _vt.Db.SaveChangesAsync();

        foreach (var kayit in OneriTestVerisi.EgitimVerisi())
        {
            _vt.Db.Ratings.Add(new Rating
            {
                UserId = kullanicilar[kayit.KullaniciAnahtari].Id,
                MovieId = filmler[kayit.YapimAnahtari].Id,
                Score = (int)kayit.Puan
            });
        }

        await _vt.Db.SaveChangesAsync();
        return filmler.ToDictionary(f => f.Key, f => f.Value.Id);
    }

    [Fact]
    public async Task OnerileriGetir_YeniKullaniciyaPopulerYapimlariOnermeli()
    {
        await OrnekVeriYukle();
        var yeni = await KullaniciEkle("yeni");

        var sonuc = await ServisOlustur().OnerileriGetirAsync(yeni.Id, 5);

        Assert.True(sonuc.SogukBaslangic);
        Assert.Equal(5, sonuc.Oneriler.Count);
        Assert.Equal(0, sonuc.KullaniciPuanSayisi);
        Assert.All(sonuc.Oneriler, o => Assert.False(string.IsNullOrWhiteSpace(o.Neden)));
    }

    [Fact]
    public async Task OnerileriGetir_ZevkeUygunVePuanlanmamisYapimlariOnermeli()
    {
        var idler = await OrnekVeriYukle();
        var kullanici = await KullaniciEkle("asever");

        // A filmlerini seven, B filmlerini sevmeyen yeni kullanıcı
        var puanServisi = new RatingService(_vt.Db);
        await puanServisi.AddOrUpdateRatingAsync(kullanici.Id, idler[1], 5);
        await puanServisi.AddOrUpdateRatingAsync(kullanici.Id, idler[2], 5);
        await puanServisi.AddOrUpdateRatingAsync(kullanici.Id, idler[3], 5);
        await puanServisi.AddOrUpdateRatingAsync(kullanici.Id, idler[11], 1);

        var sonuc = await ServisOlustur().OnerileriGetirAsync(kullanici.Id, 5);

        Assert.False(sonuc.SogukBaslangic);
        Assert.Equal(4, sonuc.KullaniciPuanSayisi);

        var aFilmleri = OneriTestVerisi.AYapimlari.Select(no => idler[no]).ToList();
        var puanlananlar = new List<int> { idler[1], idler[2], idler[3], idler[11] };

        Assert.All(sonuc.Oneriler, o => Assert.Contains(o.MovieId, aFilmleri));
        Assert.All(sonuc.Oneriler, o => Assert.DoesNotContain(o.MovieId, puanlananlar));
    }

    [Fact]
    public async Task OnerileriGetir_SadeceYorumYazanKullaniciIcinDuygudanPuanKullanmali()
    {
        var idler = await OrnekVeriYukle();
        var kullanici = await KullaniciEkle("yorumcu");

        // Hiç puan vermiyor, sadece yorum yazıyor: A filmlerine olumlu, B filmine olumsuz
        _vt.Db.Reviews.AddRange(
            new Review { UserId = kullanici.Id, MovieId = idler[1], Metin = "Harika", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.95f },
            new Review { UserId = kullanici.Id, MovieId = idler[2], Metin = "Bayıldım", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.9f },
            new Review { UserId = kullanici.Id, MovieId = idler[12], Metin = "Berbat", DuyguEtiketi = "Olumsuz", DuyguSkoru = 0.05f });
        await _vt.Db.SaveChangesAsync();

        var sonuc = await ServisOlustur().OnerileriGetirAsync(kullanici.Id, 5);

        Assert.False(sonuc.SogukBaslangic);
        Assert.Equal(0, sonuc.KullaniciPuanSayisi);
        Assert.Equal(3, sonuc.KullaniciYorumSayisi);

        // Yorum yazdığı filmler önerilmez, öneriler A türünden gelir
        var aFilmleri = OneriTestVerisi.AYapimlari.Select(no => idler[no]).ToList();
        Assert.All(sonuc.Oneriler, o => Assert.Contains(o.MovieId, aFilmleri));
        Assert.DoesNotContain(idler[1], sonuc.Oneriler.Select(o => o.MovieId).ToList());
    }

    [Fact]
    public async Task OnerileriGetir_OnerileriTabloyaKaydetmeliVeTekrardaYenilemeli()
    {
        await OrnekVeriYukle();
        var kullanici = await KullaniciEkle("kayit");
        var servis = ServisOlustur();

        await servis.OnerileriGetirAsync(kullanici.Id, 6);
        var ikinci = await servis.OnerileriGetirAsync(kullanici.Id, 4);

        var kayitlar = await _vt.Db.Recommendations
            .Where(r => r.UserId == kullanici.Id)
            .OrderBy(r => r.Sira)
            .ToListAsync();

        // Eski öneriler silinip yenileri yazılmalı
        Assert.Equal(4, kayitlar.Count);
        Assert.Equal(ikinci.Oneriler.Select(o => o.MovieId).ToList(), kayitlar.Select(r => r.MovieId).ToList());
        Assert.Equal(new List<int> { 1, 2, 3, 4 }, kayitlar.Select(r => r.Sira).ToList());
    }

    [Fact]
    public async Task OnerileriGetir_IzlemeListesindekileriOnermemeli()
    {
        var idler = await OrnekVeriYukle();
        var kullanici = await KullaniciEkle("listeci");
        var servis = ServisOlustur();

        var ilk = await servis.OnerileriGetirAsync(kullanici.Id, 3);
        int listeyeEklenen = ilk.Oneriler[0].MovieId;

        await new WatchlistService(_vt.Db).EkleAsync(kullanici.Id, listeyeEklenen);

        var sonraki = await servis.OnerileriGetirAsync(kullanici.Id, 20);
        Assert.DoesNotContain(listeyeEklenen, sonraki.Oneriler.Select(o => o.MovieId).ToList());
        Assert.Equal(idler.Count - 1, sonraki.Oneriler.Count);
    }

    [Fact]
    public async Task OnerileriGetir_OlumluYuzdesiniHesaplamali()
    {
        var film = new Movie { Title = "Tek Film", Type = "Film" };
        _vt.Db.Movies.Add(film);
        var yazar = await KullaniciEkle("yazar");
        await _vt.Db.SaveChangesAsync();

        _vt.Db.Reviews.AddRange(
            new Review { UserId = yazar.Id, MovieId = film.Id, Metin = "a", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.9f },
            new Review { UserId = yazar.Id, MovieId = film.Id, Metin = "b", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.8f },
            new Review { UserId = yazar.Id, MovieId = film.Id, Metin = "c", DuyguEtiketi = "Olumsuz", DuyguSkoru = 0.1f },
            new Review { UserId = yazar.Id, MovieId = film.Id, Metin = "d", DuyguEtiketi = "Nötr", DuyguSkoru = 0.5f });
        await _vt.Db.SaveChangesAsync();

        var okuyucu = await KullaniciEkle("okuyucu");
        var sonuc = await ServisOlustur().OnerileriGetirAsync(okuyucu.Id, 5);

        var oneri = Assert.Single(sonuc.Oneriler);
        Assert.Equal(4, oneri.YorumSayisi);
        Assert.Equal(50.0, oneri.OlumluYuzdesi);
    }

    [Fact]
    public async Task OnerileriGetir_HicVeriYokkenDeCalismali()
    {
        _vt.Db.Movies.AddRange(
            new Movie { Title = "Boş 1", Type = "Film" },
            new Movie { Title = "Boş 2", Type = "Dizi" });
        await _vt.Db.SaveChangesAsync();
        var kullanici = await KullaniciEkle("ilk");

        var sonuc = await ServisOlustur().OnerileriGetirAsync(kullanici.Id, 10);

        Assert.Equal(2, sonuc.Oneriler.Count);
        Assert.True(sonuc.SogukBaslangic);
    }

    [Fact]
    public async Task OnerileriGetir_VeritabanindaOlmayanKullaniciIcinHataVermemeli()
    {
        await OrnekVeriYukle();

        var sonuc = await ServisOlustur().OnerileriGetirAsync(99999, 3);

        Assert.Equal(3, sonuc.Oneriler.Count);
        Assert.Empty(_vt.Db.Recommendations.Where(r => r.UserId == 99999));
    }

    [Fact]
    public async Task ModeliEgit_RmseKaydetmeliVeModelDosyasiOlusturmali()
    {
        await OrnekVeriYukle();

        var surum = await ServisOlustur().ModeliEgitAsync();

        Assert.Equal("OneriSistemi", surum.ModelTipi);
        Assert.NotNull(surum.Rmse);
        Assert.NotNull(surum.Mae);
        Assert.True(surum.Rmse < 1.5, $"RMSE: {surum.Rmse}");
        Assert.Equal(OneriTestVerisi.EgitimVerisi().Count, surum.VeriSayisi);

        Assert.True(File.Exists(_modelYolu));
        Assert.Single(_vt.Db.ModelSurumleri.Where(m => m.ModelTipi == "OneriSistemi"));
        Assert.Contains(_vt.Db.SistemLoglari.ToList(), l => l.Islem == "OneriModeliEgitimi");
    }

    [Fact]
    public async Task ModeliEgit_VeriYoksaAnlasilirHataVermeli()
    {
        await Assert.ThrowsAsync<OneriVerisiYetersizException>(
            () => ServisOlustur().ModeliEgitAsync());
    }

    [Fact]
    public async Task OnerileriGetir_KayitliModeliDisktenYuklemeli()
    {
        await OrnekVeriYukle();
        await ServisOlustur().ModeliEgitAsync();
        int egitimSayisi = await _vt.Db.ModelSurumleri.CountAsync();

        // Yeni bir depo (ör. uygulama yeniden başladı) diskteki modeli kullanmalı, tekrar eğitmemeli
        var kullanici = await KullaniciEkle("yeniden");
        await ServisOlustur().OnerileriGetirAsync(kullanici.Id, 3);

        Assert.Equal(egitimSayisi, await _vt.Db.ModelSurumleri.CountAsync());
        Assert.NotNull(MatrisAyristirmaModeli.Yukle(_modelYolu));
    }
}
