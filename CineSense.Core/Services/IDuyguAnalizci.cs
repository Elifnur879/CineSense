namespace CineSense.Core.Services;

public record DuyguSonucu(string Etiket, float Skor);

public interface IDuyguAnalizci
{
    DuyguSonucu Analiz(string yorum);
}
