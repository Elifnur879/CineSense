namespace CineSense.Core.Services;

// Duygu etiketi ve olumlu olma olasılığı
public record DuyguSonucu(string Etiket, float Skor);

public interface IDuyguAnalizci
{
    DuyguSonucu Analiz(string yorum);
}
