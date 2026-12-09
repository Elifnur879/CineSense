using CineSense.Core.Services;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace CineSense.ML;

public class DuyguAnalizci : IDuyguAnalizci
{
    // Eşik analizinde bulunan değerler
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

        // PredictionEngine aynı anda birden fazla isteği işleyemediği için lock kullanıyoruz
        lock (_kilit)
        {
            tahmin = _motor.Predict(new DuyguGirdisi { Metin = yorum });
        }

        // Yorumun olumlu olma olasılığı
        var skor = tahmin.Probability;
        return new DuyguSonucu(EtiketBelirle(skor), skor);
    }

    public static string EtiketBelirle(float skor)
    {
        // İki eşik arasında kalan yorumlar nötr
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
