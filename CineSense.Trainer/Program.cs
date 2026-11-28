using Microsoft.ML;
using Microsoft.ML.Data;

var ml = new MLContext(seed: 1);


var veri = ml.Data.LoadFromTextFile<YorumVerisi>(
    "data.csv", hasHeader: true, separatorChar: ';');


var pipeline = ml.Transforms.Text
    .FeaturizeText("Features", nameof(YorumVerisi.Metin))
    .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
        labelColumnName: nameof(YorumVerisi.Etiket),
        featureColumnName: "Features"));


var model = pipeline.Fit(veri);


var motor = ml.Model.CreatePredictionEngine<YorumVerisi, YorumTahmini>(model);

string[] denemeler =
{
    "bu film harikaydı",
    "çok kötü ve sıkıcıydı",
    "tavsiye ederim güzel film"
};

foreach (var yorum in denemeler)
{
    var sonuc = motor.Predict(new YorumVerisi { Metin = yorum });
    var etiket = sonuc.Tahmin ? "OLUMLU" : "OLUMSUZ";
    Console.WriteLine($"{yorum} -> {etiket} (%{sonuc.Probability * 100:F0})");
}

public class YorumVerisi
{
    [LoadColumn(0)] public string Metin { get; set; } = "";
    [LoadColumn(1)] public bool Etiket { get; set; }
}

public class YorumTahmini
{
    [ColumnName("PredictedLabel")] public bool Tahmin { get; set; }
    public float Probability { get; set; }
}
