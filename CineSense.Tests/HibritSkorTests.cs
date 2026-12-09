using CineSense.ML.Oneri;
using Xunit;

namespace CineSense.Tests;

// Kişi 3 - Puan + yorum duygusu hibrit skor testleri
public class HibritSkorTests
{
    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(0.5f, 3f)]
    [InlineData(1f, 5f)]
    [InlineData(0.75f, 4f)]
    [InlineData(-0.3f, 1f)]  // aralık dışı değerler sınırlanır
    [InlineData(1.7f, 5f)]
    public void DuygudanPuan_DuyguSkorunu1Ile5ArasinaCevirmeli(float duygu, float beklenen)
    {
        Assert.Equal(beklenen, HibritSkorHesaplayici.DuygudanPuan(duygu), 3);
    }

    [Fact]
    public void EtkinPuan_HicVeriYoksaNullDonmeli()
    {
        Assert.Null(HibritSkorHesaplayici.EtkinPuan(null, null));
    }

    [Fact]
    public void EtkinPuan_SadecePuanVarsaPuaniDonmeli()
    {
        Assert.Equal(4f, HibritSkorHesaplayici.EtkinPuan(4f, null));
    }

    [Fact]
    public void EtkinPuan_SadeceYorumVarsaDuygudanPuanUretmeli()
    {
        // Puan vermeyip sadece olumlu yorum yazan kullanıcı → yüksek tahmini puan
        Assert.Equal(4f, HibritSkorHesaplayici.EtkinPuan(null, 0.75f)!.Value, 3);
        Assert.Equal(1.4f, HibritSkorHesaplayici.EtkinPuan(null, 0.1f)!.Value, 3);
    }

    [Fact]
    public void EtkinPuan_PuanVeYorumBirlikteAgirlikliOrtalamaOlmali()
    {
        // 5 puan ama çok olumsuz yorum (1 yıldız) → 0.7*5 + 0.3*1 = 3.8
        float sonuc = HibritSkorHesaplayici.EtkinPuan(5f, 0f, 0.3f)!.Value;
        Assert.Equal(3.8f, sonuc, 3);
    }

    [Fact]
    public void Guven_YorumSayisiArttikcaArtmali()
    {
        Assert.Equal(0f, HibritSkorHesaplayici.Guven(0));
        Assert.True(HibritSkorHesaplayici.Guven(1) < HibritSkorHesaplayici.Guven(10));
        Assert.True(HibritSkorHesaplayici.Guven(1000) < 1f);
        Assert.Equal(0.5f, HibritSkorHesaplayici.Guven(HibritSkorHesaplayici.GuvenYarilanmaSayisi), 3);
    }

    [Fact]
    public void HibritSkor_YorumYoksaModelTahminiDegismemeli()
    {
        Assert.Equal(3.7f, HibritSkorHesaplayici.HibritSkor(3.7f, null, 0));
        Assert.Equal(3.7f, HibritSkorHesaplayici.HibritSkor(3.7f, 0.9f, 0));
    }

    [Fact]
    public void HibritSkor_OlumluYorumlarSkoruArtirmali_OlumsuzlarAzaltmali()
    {
        float temel = 3f;

        float olumlu = HibritSkorHesaplayici.HibritSkor(temel, 0.95f, 20);
        float olumsuz = HibritSkorHesaplayici.HibritSkor(temel, 0.05f, 20);

        Assert.True(olumlu > temel);
        Assert.True(olumsuz < temel);
    }

    [Fact]
    public void HibritSkor_YorumSayisiArttikcaDuygununEtkisiArtmali()
    {
        float azYorum = HibritSkorHesaplayici.HibritSkor(3f, 1f, 1);
        float cokYorum = HibritSkorHesaplayici.HibritSkor(3f, 1f, 50);

        Assert.True(cokYorum > azYorum);
    }

    [Fact]
    public void HibritSkor_SonucHerZaman1Ile5ArasindaOlmali()
    {
        Assert.InRange(HibritSkorHesaplayici.HibritSkor(5f, 1f, 1000, 1f), 1f, 5f);
        Assert.InRange(HibritSkorHesaplayici.HibritSkor(1f, 0f, 1000, 1f), 1f, 5f);
        Assert.InRange(HibritSkorHesaplayici.HibritSkor(7f, null, 0), 1f, 5f);
    }
}
