using CineSense.Core.Services;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace CineSense.ML;

public class DuyguAnalizci : IDuyguAnalizci
{
    // Eşikler 28.744 film yorumu üzerinde taranarak seçildi (3 sınıflı doğruluk %62,3)
    public const float OlumsuzEsigi = 0.20f;
    public const float OlumluEsigi = 0.65f;

    private readonly MLContext _ml = new();
    private readonly PredictionEngine<DuyguGirdisi, DuyguTahmini> _motor;
    private readonly object _kilit = new();

    public DuyguAnalizci(string modelYolu)
    {
        var model = _ml.Model.Load(modelYolu, out _);
        _motor = _ml.Model.CreatePredictionEngine<DuyguGirdisi, DuyguTahmini>(model);
    }

    public DuyguSonucu Analiz(string yorum)
    {
        DuyguTahmini tahmin;
        lock (_kilit)
        {
            tahmin = _motor.Predict(new DuyguGirdisi { Metin = yorum });
        }

        var skor = tahmin.Probability;   // 0 ile 1 arası: yorumun olumlu olma ihtimali
        return new DuyguSonucu(EtiketBelirle(skor), skor);
    }

    public static string EtiketBelirle(float skor)
    {
        if (skor >= OlumluEsigi) return "Olumlu";
        if (skor <= OlumsuzEsigi) return "Olumsuz";
        return "Nötr";
    }
}

public class DuyguGirdisi
{
    public string Metin { get; set; } = "";
    public bool Etiket { get; set; }
}

public class DuyguTahmini
{
    [ColumnName("PredictedLabel")] public bool Tahmin { get; set; }
    public float Probability { get; set; }
}


