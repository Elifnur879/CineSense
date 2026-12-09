
using Microsoft.ML;
using Microsoft.ML.Data;

// Eşik analizi için
if (args.Length > 0 && args[0] == "esik")
{
    EsikAnalizi.Calistir();
    return;
}

var ml = new MLContext(seed: 1);

// Veri setini okuma
var okuyucu = ml.Data.CreateTextLoader<HamYorum>(new TextLoader.Options
{
    Separators = new[] { ',' },
    HasHeader = true,
    AllowQuoting = true,
    ReadMultilines = true
});
var hamVeri = okuyucu.Load("film-yorumlari.csv");
var hamListe = ml.Data.CreateEnumerable<HamYorum>(hamVeri, reuseRowObject: false).ToList();

Console.WriteLine($"Toplam yorum: {hamListe.Count}");
foreach (var grup in hamListe.GroupBy(y => y.Puan).OrderBy(g => g.Key))
    Console.WriteLine($"Puan {grup.Key}: {grup.Count()} yorum");

// 4 ve üzeri olumlu, 2 ve altı olumsuz
// Arada kalan puanlar eğitime dahil edilmiyor
var etiketli = hamListe
    .Where(y => !string.IsNullOrWhiteSpace(y.Yorum) && (y.Puan >= 4 || y.Puan <= 2))
    .Select(y => new YorumVerisi { Metin = y.Yorum, Etiket = y.Puan >= 4 })
    .ToList();

Console.WriteLine($"Olumlu: {etiketli.Count(e => e.Etiket)}, Olumsuz: {etiketli.Count(e => !e.Etiket)}");

var veri = ml.Data.LoadFromEnumerable(etiketli);

// %80 eğitim, %20 test
var bolunmus = ml.Data.TrainTestSplit(veri, testFraction: 0.2);

// Metni sayısal özelliklere çevirme ve sınıflandırma
var pipeline = ml.Transforms.Text
    .FeaturizeText("Features", nameof(YorumVerisi.Metin))
    .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
        labelColumnName: nameof(YorumVerisi.Etiket),
        featureColumnName: "Features"));

Console.WriteLine("Eğitim başlıyor...");
var model = pipeline.Fit(bolunmus.TrainSet);

// Modelin test sonuçları
var tahminler = model.Transform(bolunmus.TestSet);
var metrikler = ml.BinaryClassification.Evaluate(
    tahminler, labelColumnName: nameof(YorumVerisi.Etiket));

Console.WriteLine($"Accuracy: {metrikler.Accuracy:P1}");
Console.WriteLine($"F1: {metrikler.F1Score:P1}");

ml.Model.Save(model, bolunmus.TrainSet.Schema, "duygu-model.zip");
Console.WriteLine("Model kaydedildi: duygu-model.zip");

// Örnek yorumlarla deneme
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
    var emin = sonuc.Tahmin ? sonuc.Probability : 1 - sonuc.Probability;
    Console.WriteLine($"{yorum} -> {etiket} (%{emin * 100:F0} emin)");
}

public class HamYorum
{
    [LoadColumn(0)] public string Yorum { get; set; } = "";
    [LoadColumn(1)] public float Puan { get; set; }
}

public class YorumVerisi
{
    public string Metin { get; set; } = "";
    public bool Etiket { get; set; }
}

public class YorumTahmini
{
    [ColumnName("PredictedLabel")] public bool Tahmin { get; set; }
    public float Probability { get; set; }
}
