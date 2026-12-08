using CineSense.Core.Entities;
using CineSense.Core.Services;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace CineSense.ML;

public class ModelEgitimService : IModelEgitimService
{
    private class HamYorum
    {
        [LoadColumn(0)] public string Yorum { get; set; } = "";
        [LoadColumn(1)] public float Puan { get; set; }
    }

    private class YorumVerisi
    {
        public string Metin { get; set; } = "";
        public bool Etiket { get; set; }
    }

    public ModelSurumu DuyguModeliniYenidenEgit(string csvYolu, string ciktiModelYolu)
    {
        if (!File.Exists(csvYolu))
            throw new FileNotFoundException($"Eğitim veri seti bulunamadı: {csvYolu}");

        var ml = new MLContext(seed: 1);

        var okuyucu = ml.Data.CreateTextLoader<HamYorum>(new TextLoader.Options
        {
            Separators = new[] { ',' },
            HasHeader = true,
            AllowQuoting = true,
            ReadMultilines = true
        });

        var hamVeri = okuyucu.Load(csvYolu);
        var hamListe = ml.Data.CreateEnumerable<HamYorum>(hamVeri, reuseRowObject: false).ToList();

        var etiketli = hamListe
            .Where(y => !string.IsNullOrWhiteSpace(y.Yorum) && (y.Puan >= 4 || y.Puan <= 2))
            .Select(y => new YorumVerisi { Metin = y.Yorum, Etiket = y.Puan >= 4 })
            .ToList();

        var veri = ml.Data.LoadFromEnumerable(etiketli);
        var bolunmus = ml.Data.TrainTestSplit(veri, testFraction: 0.2);

        var pipeline = ml.Transforms.Text
            .FeaturizeText("Features", nameof(YorumVerisi.Metin))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: nameof(YorumVerisi.Etiket),
                featureColumnName: "Features"));

        var model = pipeline.Fit(bolunmus.TrainSet);
        var tahminler = model.Transform(bolunmus.TestSet);
        var metrikler = ml.BinaryClassification.Evaluate(
            tahminler, labelColumnName: nameof(YorumVerisi.Etiket));

        var klasor = Path.GetDirectoryName(ciktiModelYolu);
        if (!string.IsNullOrEmpty(klasor))
            Directory.CreateDirectory(klasor);

        ml.Model.Save(model, bolunmus.TrainSet.Schema, ciktiModelYolu);

        return new ModelSurumu
        {
            ModelTipi = "DuyguAnalizi",
            Surum = $"v{DateTime.UtcNow:yyyyMMdd.HHmm}",
            Accuracy = Math.Round(metrikler.Accuracy * 100, 2),
            F1Skoru = Math.Round(metrikler.F1Score * 100, 2),
            VeriSayisi = etiketli.Count,
            EgitimTarihi = DateTime.UtcNow
        };
    }
}