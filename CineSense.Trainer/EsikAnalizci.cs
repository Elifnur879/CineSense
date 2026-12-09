
using Microsoft.ML;
using Microsoft.ML.Data;

public static class EsikAnalizi
{
    public static void Calistir()
    {
        var ml = new MLContext(seed: 1);

        // Bu sefer nötr puanlar da dahil
        var okuyucu = ml.Data.CreateTextLoader<HamYorum>(new TextLoader.Options
        {
            Separators = new[] { ',' },
            HasHeader = true,
            AllowQuoting = true,
            ReadMultilines = true
        });
        var hamVeri = okuyucu.Load("film-yorumlari.csv");
        var yorumlar = ml.Data.CreateEnumerable<HamYorum>(hamVeri, reuseRowObject: false)
            .Where(y => !string.IsNullOrWhiteSpace(y.Yorum))
            .ToList();

        var model = ml.Model.Load(
            Path.Combine("..", "CineSense.ML", "Model", "duygu-model.zip"), out _);
        var motor = ml.Model.CreatePredictionEngine<YorumVerisi, YorumTahmini>(model);

        Console.WriteLine($"{yorumlar.Count} yorum için skor hesaplanıyor, biraz sürebilir...");

        // Her yorumun olumlu olma olasılığı
        var sonuclar = yorumlar
            .Select(y => (Puan: y.Puan,
                          Skor: motor.Predict(new YorumVerisi { Metin = y.Yorum }).Probability))
            .ToList();

        Console.WriteLine();
        Console.WriteLine("Puan başına model davranışı (mevcut eşik 0,4 - 0,6):");

        // İlk eşiklerle puanlara göre dağılım
        foreach (var grup in sonuclar.GroupBy(s => s.Puan).OrderBy(g => g.Key))
        {
            double ort = grup.Average(s => s.Skor);
            double olumlu = grup.Count(s => s.Skor >= 0.6) * 100.0 / grup.Count();
            double notr = grup.Count(s => s.Skor > 0.4 && s.Skor < 0.6) * 100.0 / grup.Count();
            double olumsuz = grup.Count(s => s.Skor <= 0.4) * 100.0 / grup.Count();
            Console.WriteLine(
                $"Puan {grup.Key,3}: ort. skor {ort:F2} | Olumlu %{olumlu:F0} | Nötr %{notr:F0} | Olumsuz %{olumsuz:F0}");
        }

        // Puandan gelen etiket ile modelin tahminini karşılaştırma
        string Gercek(float puan) => puan <= 2 ? "Olumsuz" : puan >= 4 ? "Olumlu" : "Nötr";
        string Tahmin(float skor, double dusuk, double yuksek) =>
            skor >= yuksek ? "Olumlu" : skor <= dusuk ? "Olumsuz" : "Nötr";
        double Dogruluk(double dusuk, double yuksek) =>
            sonuclar.Count(s => Tahmin(s.Skor, dusuk, yuksek) == Gercek(s.Puan)) * 100.0 / sonuclar.Count;

        Console.WriteLine();
        Console.WriteLine($"Mevcut eşiklerle (0,40 - 0,60) 3 sınıflı doğruluk: %{Dogruluk(0.4, 0.6):F1}");

        // En uygun eşikleri bulmak için 0.05 aralıklarla deneme
        double enIyi = 0, enDusuk = 0, enYuksek = 0;
        for (int i = 1; i <= 10; i++)
        {
            for (int j = 10; j <= 19; j++)
            {
                double dusuk = i * 0.05, yuksek = j * 0.05;
                double d = Dogruluk(dusuk, yuksek);
                if (d > enIyi) { enIyi = d; enDusuk = dusuk; enYuksek = yuksek; }
            }
        }
        Console.WriteLine($"En iyi eşikler: {enDusuk:F2} - {enYuksek:F2} (3 sınıflı doğruluk: %{enIyi:F1})");
    }
}
