using CineSense.ML.Oneri;

namespace CineSense.Tests;

// Kişi 3 - Öneri testleri için yapay ama tutarlı veri seti.
// 1-10 arası yapımlar "A türü", 11-20 arası "B türü".
// A sever kullanıcılar (1-10) A yapımlarına 5, B yapımlarına 1 verir; B severler tersini.
// (kullanıcı + yapım) % 5 == 0 olan çiftler eğitimden çıkarılır, test için saklanır.
public static class OneriTestVerisi
{
    public static readonly int[] AYapimlari = Enumerable.Range(1, 10).ToArray();
    public static readonly int[] BYapimlari = Enumerable.Range(11, 10).ToArray();
    public static readonly int[] TumYapimlar = AYapimlari.Concat(BYapimlari).ToArray();

    public static bool ASever(int kullanici) => kullanici <= 10;

    public static float GercekPuan(int kullanici, int yapim)
    {
        bool aYapimi = yapim <= 10;
        return ASever(kullanici) == aYapimi ? 5f : 1f;
    }

    public static bool TesteAyrildi(int kullanici, int yapim) => (kullanici + yapim) % 5 == 0;

    public static List<PuanKaydi> EgitimVerisi()
    {
        var veri = new List<PuanKaydi>();
        for (int k = 1; k <= 20; k++)
            foreach (int y in TumYapimlar)
                if (!TesteAyrildi(k, y))
                    veri.Add(new PuanKaydi(k, y, GercekPuan(k, y)));
        return veri;
    }

    public static List<PuanKaydi> TestVerisi()
    {
        var veri = new List<PuanKaydi>();
        for (int k = 1; k <= 20; k++)
            foreach (int y in TumYapimlar)
                if (TesteAyrildi(k, y))
                    veri.Add(new PuanKaydi(k, y, GercekPuan(k, y)));
        return veri;
    }

    // Küçük veri seti için hızlı ve yakınsayan ayarlar
    public static MatrisAyristirmaAyarlari TestAyarlari() => new()
    {
        FaktorSayisi = 5,
        IterasyonSayisi = 300,
        OgrenmeOrani = 0.02f,
        Duzenlilestirme = 0.02f,
        RastgeleTohum = 7
    };
}
