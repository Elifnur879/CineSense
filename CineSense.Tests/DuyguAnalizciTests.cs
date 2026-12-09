using CineSense.ML;
using Xunit;

namespace CineSense.Tests;

public class DuyguAnalizciTests
{
    // Bu testlerde gerçek modeli kullanıyoruz
    private static DuyguAnalizci Olustur()
    {
        var yol = Path.Combine(AppContext.BaseDirectory, "Model", "duygu-model.zip");
        return new DuyguAnalizci(yol);
    }

    [Fact]
    public void OlumluYorum_OlumluDonmeli()
    {
        var sonuc = Olustur().Analiz("Harika bir film, kesinlikle tavsiye ederim, çok beğendim.");

        Assert.Equal("Olumlu", sonuc.Etiket);
    }

    [Fact]
    public void OlumsuzYorum_OlumsuzDonmeli()
    {
        var sonuc = Olustur().Analiz("Berbat bir filmdi, çok sıkıcıydı, vaktim çöpe gitti.");

        Assert.Equal("Olumsuz", sonuc.Etiket);
    }

    [Fact]
    public void Skor_SifirIleBirArasindaOlmali()
    {
        var sonuc = Olustur().Analiz("Fena değildi ama çok da iyi sayılmaz.");

        Assert.InRange(sonuc.Skor, 0f, 1f);
    }

    [Fact]
    public void OlumluYorumunSkoru_OlumsuzdanYuksekOlmali()
    {
        var analizci = Olustur();

        var olumlu = analizci.Analiz("Muhteşem bir senaryo ve harika oyunculuk, bayıldım.");
        var olumsuz = analizci.Analiz("Rezalet bir film, hiç beğenmedim, pişmanım.");

        Assert.True(olumlu.Skor > olumsuz.Skor);
    }
}
