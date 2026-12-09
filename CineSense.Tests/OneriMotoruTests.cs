using CineSense.ML.Oneri;
using Xunit;

namespace CineSense.Tests;

// Kişi 3 - Öneri sıralama motoru testleri (hibrit skor ve soğuk başlangıç)
public class OneriMotoruTests
{
    private static readonly IReadOnlyDictionary<int, YapimDuyguOzeti> DuyguYok =
        new Dictionary<int, YapimDuyguOzeti>();

    private static MatrisAyristirmaModeli ModelOlustur() =>
        MatrisAyristirmaModeli.Egit(OneriTestVerisi.EgitimVerisi(), OneriTestVerisi.TestAyarlari());

    [Fact]
    public void OneriUret_VerisiOlmayanKullaniciyaPopulerYapimlariOnermeli()
    {
        // Yapım 1 çok kişiden yüksek puan almış, yapım 2 az kişiden, yapım 3 düşük puan almış
        var veri = new List<PuanKaydi>();
        for (int k = 1; k <= 30; k++) veri.Add(new PuanKaydi(k, 1, 4.8f));
        veri.Add(new PuanKaydi(1, 2, 5f));
        for (int k = 1; k <= 30; k++) veri.Add(new PuanKaydi(k, 3, 1.5f));
        var model = MatrisAyristirmaModeli.Egit(veri, OneriTestVerisi.TestAyarlari());

        var motor = new OneriMotoru(model);
        var oneriler = motor.OneriUret(new Dictionary<int, float>(), new[] { 1, 2, 3 }, DuyguYok, 3);

        Assert.Equal(new List<int> { 1, 2, 3 }, oneriler.Select(o => o.YapimId).ToList());
        Assert.All(oneriler, o => Assert.Equal(OneriNedeni.Populer, o.Neden));
        Assert.All(oneriler, o => Assert.Null(o.BenzerYapimId));
    }

    [Fact]
    public void OneriUret_KullaniciZevkineGoreSiralamali()
    {
        var motor = new OneriMotoru(ModelOlustur());

        // Yeni kullanıcı: A yapımlarını seviyor, B yapımlarını sevmiyor
        var puanlar = new Dictionary<int, float>
        {
            { 1, 5f }, { 2, 5f }, { 3, 5f }, { 11, 1f }, { 12, 1f }
        };

        var oneriler = motor.OneriUret(puanlar, OneriTestVerisi.TumYapimlar, DuyguYok, 5);

        Assert.Equal(5, oneriler.Count);
        Assert.All(oneriler, o => Assert.Contains(o.YapimId, OneriTestVerisi.AYapimlari.ToList()));
        Assert.All(oneriler, o => Assert.NotEqual(OneriNedeni.Populer, o.Neden));
    }

    [Fact]
    public void OneriUret_BenzerYapimNedeniBegenilenYapimiGostermeli()
    {
        var motor = new OneriMotoru(ModelOlustur());
        var puanlar = new Dictionary<int, float> { { 1, 5f }, { 2, 5f }, { 11, 1f } };

        var oneriler = motor.OneriUret(puanlar, OneriTestVerisi.TumYapimlar, DuyguYok, 3);

        var benzerler = oneriler.Where(o => o.Neden == OneriNedeni.BenzerYapim).ToList();
        Assert.NotEmpty(benzerler);
        // "Beğendiğin için" gösterilen yapım, kullanıcının 5 verdiği yapımlardan biri olmalı
        Assert.All(benzerler, o => Assert.Contains(o.BenzerYapimId!.Value, new List<int> { 1, 2 }));
    }

    [Fact]
    public void OneriUret_PuanlananVeHaricTutulanYapimlariOnermemeli()
    {
        var motor = new OneriMotoru(ModelOlustur());
        var puanlar = new Dictionary<int, float> { { 1, 5f }, { 2, 5f } };
        var haric = new HashSet<int> { 3, 4 };

        var oneriler = motor.OneriUret(puanlar, OneriTestVerisi.TumYapimlar, DuyguYok, 20, haric);

        var idler = oneriler.Select(o => o.YapimId).ToList();
        Assert.DoesNotContain(1, idler);
        Assert.DoesNotContain(2, idler);
        Assert.DoesNotContain(3, idler);
        Assert.DoesNotContain(4, idler);
        Assert.Equal(16, idler.Count);
        Assert.Equal(idler.Count, idler.Distinct().Count());
    }

    [Fact]
    public void OneriUret_IstenenAdetKadarDonmeli()
    {
        var motor = new OneriMotoru(ModelOlustur());

        Assert.Equal(4, motor.OneriUret(new Dictionary<int, float>(), OneriTestVerisi.TumYapimlar, DuyguYok, 4).Count);
        Assert.Empty(motor.OneriUret(new Dictionary<int, float>(), OneriTestVerisi.TumYapimlar, DuyguYok, 0));
    }

    [Fact]
    public void OneriUret_OlumluYorumluYapimOneCikmali()
    {
        // Model açısından birbirinin aynısı iki yapım
        var veri = new List<PuanKaydi>();
        for (int k = 1; k <= 20; k++)
        {
            veri.Add(new PuanKaydi(k, 1, 4f));
            veri.Add(new PuanKaydi(k, 2, 4f));
        }
        var model = MatrisAyristirmaModeli.Egit(veri, OneriTestVerisi.TestAyarlari());

        // Yapım 2'nin yorumları çok olumlu, yapım 1'inkiler olumsuz
        var duygular = new Dictionary<int, YapimDuyguOzeti>
        {
            { 1, new YapimDuyguOzeti(0.1f, 30) },
            { 2, new YapimDuyguOzeti(0.95f, 30) }
        };

        var motor = new OneriMotoru(model);
        var oneriler = motor.OneriUret(new Dictionary<int, float>(), new[] { 1, 2 }, duygular, 2);

        Assert.Equal(2, oneriler[0].YapimId);
        Assert.True(oneriler[0].HibritSkor > oneriler[1].HibritSkor);
    }

    [Fact]
    public void OneriUret_ModelinBilmedigiYeniYapimlarDaAdayOlabilmeli()
    {
        var motor = new OneriMotoru(ModelOlustur());

        // 500 numaralı yapım katalogda var ama hiç puan almamış
        var oneriler = motor.OneriUret(new Dictionary<int, float>(), new[] { 500 }, DuyguYok, 5);

        var tek = Assert.Single(oneriler);
        Assert.Equal(500, tek.YapimId);
        Assert.InRange(tek.HibritSkor, 1f, 5f);
    }
}
