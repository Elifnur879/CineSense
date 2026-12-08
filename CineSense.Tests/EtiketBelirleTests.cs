using CineSense.ML;
using Xunit;

namespace CineSense.Tests;

public class EtiketBelirleTests
{
    [Theory]
    [InlineData(0.99f, "Olumlu")]
    [InlineData(0.65f, "Olumlu")]
    [InlineData(0.64f, "Nötr")]
    [InlineData(0.50f, "Nötr")]
    [InlineData(0.21f, "Nötr")]
    [InlineData(0.20f, "Olumsuz")]
    [InlineData(0.01f, "Olumsuz")]
    public void Skor_DogruEtiketeDonusmeli(float skor, string beklenen)
    {
        Assert.Equal(beklenen, DuyguAnalizci.EtiketBelirle(skor));
    }
}
