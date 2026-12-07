
using System;
using System.IO;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensMergeTest
    {
        public void Test()
        {
            string dataPath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "MovieLens");

            var ratingReader = new MovieLensDataReader();
            var movieReader = new MovieLensMovieReader();

            // Ham puanları oku.
            var ratings = ratingReader.ReadRatings(
                Path.Combine(dataPath, "ratings.csv"));

            // Puanları temizle.
            var cleanRatings = ratingReader.CleanRatings(ratings);

            // Filmleri oku.
            var movies = movieReader.ReadMovies(
                Path.Combine(dataPath, "movies.csv"));

            // Temiz puanları filmlerle birleştir.
            var merger = new MovieLensDataMerger();

            var mergedData = merger.MergeData(
                cleanRatings, movies);

            // Birleştirilmiş verileri kaydet.
            string outputPath = Path.Combine(
                dataPath,
                "merged_ratings.csv");

            merger.SaveMergedData(mergedData, outputPath);

            Console.WriteLine(
                "Ham kayıt sayısı: " + ratings.Count);

            Console.WriteLine(
                "Temiz kayıt sayısı: " + cleanRatings.Count);

            Console.WriteLine(
                "Birleştirilen kayıt sayısı: " + mergedData.Count);

            Console.WriteLine(
                "Birleştirilmiş dosya kaydedildi: " + outputPath);

            Console.WriteLine("\nİlk 5 kayıt:");

            foreach (var item in mergedData.Take(5))
            {
                Console.WriteLine(
                    $"Kullanıcı: {item.UserId}, " +
                    $"Film: {item.Title}, " +
                    $"Puan: {item.Rating}");
            }
        }
    }
}
