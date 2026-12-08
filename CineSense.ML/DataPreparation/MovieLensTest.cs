
using System;
using System.IO;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensTest
    {
        public void Test()
        {
            string filePath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "MovieLens",
                "ratings.csv");

            var reader = new MovieLensDataReader();

            // Ham verileri oku.
            var ratings = reader.ReadRatings(filePath);

            // Verileri temizle.
            var cleanRatings = reader.CleanRatings(ratings);

            // Çıktı dosyasının yolunu belirle.
            string outputPath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "MovieLens",
                "clean_ratings.csv");

            // Temiz verileri kaydet.
            reader.SaveCleanRatings(cleanRatings, outputPath);

            Console.WriteLine("Ham veri sayısı: " + ratings.Count);

            Console.WriteLine(
                "Temiz veri sayısı: " + cleanRatings.Count);

            Console.WriteLine(
                "Çıkarılan kayıt sayısı: " +
                (ratings.Count - cleanRatings.Count));

            Console.WriteLine(
                "\nTemiz veriler kaydedildi: " + outputPath);
        }
    }
}
