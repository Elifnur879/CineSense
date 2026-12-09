using CineSense.ML.Oneri;
using Xunit;

namespace CineSense.Tests;

// Kişi 3 - Matrix Factorization modeli testleri
public class MatrisAyristirmaTests
{
    [Fact]
    public void Egit_GorulmeyenPuanlariDogruTahminEtmeli()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        foreach (var kayit in OneriTestVerisi.TestVerisi())
        {
            float tahmin = model.Tahmin(kayit.KullaniciAnahtari, kayit.YapimAnahtari);

            if (kayit.Puan >= 5f)
                Assert.True(tahmin > 4f, $"Kullanıcı {kayit.KullaniciAnahtari}, yapım {kayit.YapimAnahtari}: {tahmin}");
            else
                Assert.True(tahmin < 2f, $"Kullanıcı {kayit.KullaniciAnahtari}, yapım {kayit.YapimAnahtari}: {tahmin}");
        }
    }

    [Fact]
    public void Degerlendir_TestHatasiOrtalamaTahmindenDusukOlmali()
    {
        var egitim = OneriTestVerisi.EgitimVerisi();
        var test = OneriTestVerisi.TestVerisi();

        var model = MatrisAyristirmaModeli.Egit(egitim, OneriTestVerisi.TestAyarlari());
        var (rmse, mae) = model.Degerlendir(test);

        // Herkese genel ortalamayı tahmin eden basit yöntemin hatası
        double ortalama = egitim.Average(p => p.Puan);
        double basitRmse = Math.Sqrt(test.Average(p => Math.Pow(p.Puan - ortalama, 2)));

        Assert.True(rmse < basitRmse / 2, $"RMSE {rmse}, basit yöntem {basitRmse}");
        Assert.True(mae <= rmse);
        Assert.True(rmse >= 0);
    }

    [Fact]
    public void Tahmin_HerZaman1Ile5ArasindaOlmali()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        for (int k = -3; k <= 25; k++)
        {
            for (int y = -3; y <= 25; y++)
            {
                float tahmin = model.Tahmin(k, y);
                Assert.InRange(tahmin, 1f, 5f);
            }
        }
    }

    [Fact]
    public void Tahmin_BilinmeyenKullaniciVeYapimdaGenelOrtalamayiVermeli()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        Assert.Equal(MatrisAyristirmaModeli.Sinirla(model.GenelOrtalama), model.Tahmin(999, 999));
    }

    [Fact]
    public void Egit_AyniTohumlaAyniModeliUretmeli()
    {
        var veri = OneriTestVerisi.EgitimVerisi();

        var model1 = MatrisAyristirmaModeli.Egit(veri, OneriTestVerisi.TestAyarlari());
        var model2 = MatrisAyristirmaModeli.Egit(veri, OneriTestVerisi.TestAyarlari());

        Assert.Equal(model1.Tahmin(3, 15), model2.Tahmin(3, 15));
        Assert.Equal(model1.Tahmin(12, 4), model2.Tahmin(12, 4));
    }

    [Fact]
    public void Egit_BosVeriyleHataFirlatmali()
    {
        Assert.Throws<ArgumentException>(
            () => MatrisAyristirmaModeli.Egit(new List<PuanKaydi>()));
    }

    [Fact]
    public void KullaniciVektoruHesapla_YeniKullaniciyiYenidenEgitmedenTanimali()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        // Modelin hiç görmediği, sadece 3 A yapımını beğenip 1 B yapımını beğenmeyen kullanıcı
        var puanlar = new Dictionary<int, float> { { 1, 5f }, { 2, 5f }, { 3, 4.5f }, { 11, 1f } };
        var vektor = model.KullaniciVektoruHesapla(puanlar);

        float aTahmini = model.Tahmin(vektor, 7);   // görmediği A yapımı
        float bTahmini = model.Tahmin(vektor, 17);  // görmediği B yapımı

        Assert.True(aTahmini > bTahmini + 1.5f, $"A: {aTahmini}, B: {bTahmini}");
    }

    [Fact]
    public void KullaniciVektoruHesapla_BilinmeyenYapimlarIleSifirVektorDonmeli()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        var vektor = model.KullaniciVektoruHesapla(new Dictionary<int, float> { { 500, 5f } });

        Assert.Equal(0f, vektor.Sapma);
        Assert.All(vektor.Faktorler.ToList(), f => Assert.Equal(0f, f));
    }

    [Fact]
    public void Benzerlik_AyniTurdekiYapimlarDahaBenzerOlmali()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        Assert.True(model.Benzerlik(1, 2) > model.Benzerlik(1, 12));
        Assert.Equal(0f, model.Benzerlik(1, 999));
    }

    [Fact]
    public void PopulerlikSkoru_AzOyluYapimiGenelOrtalamayaCekmeli()
    {
        var veri = new List<PuanKaydi>
        {
            // Yapım 1: tek bir 5 puan
            new(1, 1, 5f),
            // Yapım 2: yirmi tane 4.5 puan
        };
        for (int k = 1; k <= 20; k++) veri.Add(new PuanKaydi(k, 2, 4.5f));
        for (int k = 1; k <= 20; k++) veri.Add(new PuanKaydi(k, 3, 2f));

        var model = MatrisAyristirmaModeli.Egit(veri, OneriTestVerisi.TestAyarlari());

        Assert.True(model.PopulerlikSkoru(2) > model.PopulerlikSkoru(1));
        Assert.True(model.PopulerlikSkoru(1) > model.PopulerlikSkoru(3));
    }

    [Fact]
    public void KaydetVeYukle_AyniTahminleriVermeli()
    {
        var model = MatrisAyristirmaModeli.Egit(
            OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

        string yol = Path.Combine(Path.GetTempPath(), $"oneri-test-{Guid.NewGuid():N}.json");
        try
        {
            model.Kaydet(yol);
            var yuklenen = MatrisAyristirmaModeli.Yukle(yol);

            Assert.NotNull(yuklenen);
            Assert.Equal(model.Tahmin(4, 9), yuklenen!.Tahmin(4, 9));
            Assert.Equal(model.Tahmin(15, 3), yuklenen.Tahmin(15, 3));
            Assert.Equal(model.EgitimVeriSayisi, yuklenen.EgitimVeriSayisi);
        }
        finally
        {
            if (File.Exists(yol)) File.Delete(yol);
        }
    }

    [Fact]
    public void Yukle_DosyaYoksaNullDonmeli()
    {
        string yol = Path.Combine(Path.GetTempPath(), $"olmayan-{Guid.NewGuid():N}.json");
        Assert.Null(MatrisAyristirmaModeli.Yukle(yol));
    }

    [Fact]
    public void EgitimTestAyir_VeriyiKaybetmedenBolmeli()
    {
        var veri = OneriTestVerisi.EgitimVerisi();
        var (egitim, test) = MatrisAyristirmaModeli.EgitimTestAyir(veri, 0.2, 1);

        Assert.Equal(veri.Count, egitim.Count + test.Count);
        Assert.NotEmpty(egitim);
        Assert.NotEmpty(test);
    }
}
