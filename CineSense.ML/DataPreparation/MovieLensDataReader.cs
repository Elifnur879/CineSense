
using CsvHelper;
using System.Globalization;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensDataReader
    {
        // CSV dosyasındaki bütün puanları okur.
        public List<MovieLensRating> ReadRatings(string filePath)
        {
            using var reader = new StreamReader(filePath);

            using var csv = new CsvReader(
                reader,
                CultureInfo.InvariantCulture);

            var ratings = csv
                .GetRecords<MovieLensRating>()
                .ToList();

            return ratings;
        }

        // Toplam puan sayısını döndürür.
        public int GetRatingCount(string filePath)
        {
            var ratings = ReadRatings(filePath);

            return ratings.Count;
        }

        // Geçersiz ve tekrarlanan kayıtları temizler.
        public List<MovieLensRating> CleanRatings(
            List<MovieLensRating> ratings)
        {
            var cleanRatings = ratings
                .Where(rating =>
                    rating.UserId > 0 &&
                    rating.MovieId > 0 &&
                    rating.Rating >= 0.5f &&
                    rating.Rating <= 5.0f &&
                    rating.Rating * 2 ==
                    MathF.Round(rating.Rating * 2))
                .GroupBy(rating => new
                {
                    rating.UserId,
                    rating.MovieId
                })
                .Select(group =>
                    group.OrderByDescending(rating =>
                        rating.Timestamp).First())
                .ToList();

            return cleanRatings;
        }

        // Temizlenmiş verileri yeni bir CSV dosyasına kaydeder.
        public void SaveCleanRatings(
            List<MovieLensRating> ratings,
            string outputPath)
        {
            using var writer = new StreamWriter(outputPath);

            using var csv = new CsvWriter(
                writer,
                CultureInfo.InvariantCulture);

            csv.WriteRecords(ratings);
        }
    }
}
