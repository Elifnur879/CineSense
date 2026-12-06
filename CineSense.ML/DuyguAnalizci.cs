using Microsoft.ML;
using Microsoft.ML.Data;
using CineSense.Core.Services;

namespace CineSense.ML;

public class DuyguAnalizci : IDuyguAnalizci
{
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

        var skor = tahmin.Probability;   
        string etiket = skor >= 0.6f ? "Olumlu"
                      : skor <= 0.4f ? "Olumsuz"
                      : "Nötr";

        return new DuyguSonucu(etiket, skor);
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


