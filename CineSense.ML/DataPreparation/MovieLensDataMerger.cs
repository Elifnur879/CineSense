

using CsvHelper;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensDataMerger
    {
        // Puanları ilgili filmlerin bilgileriyle eşleştirir.
        public List<MovieLensRatingWithMovie> MergeData(
            List<MovieLensRating> ratings,
            List<MovieLensMovie> movies)
        {
            var mergedData = ratings
                .Join(
                    movies,
                    rating => rating.MovieId,
                    movie => movie.MovieId,
                    (rating, movie) => new MovieLensRatingWithMovie
                    {
                        UserId = rating.UserId,
                        MovieId = rating.MovieId,
                        Rating = rating.Rating,
                        Timestamp = rating.Timestamp,
                        Title = movie.Title,
                        Genres = movie.Genres
                    })
                .ToList();

            return mergedData;
        }

        // Birleştirilmiş verileri CSV dosyasına kaydeder.
        public void SaveMergedData(
            List<MovieLensRatingWithMovie> data,
            string outputPath)
        {
            using var writer = new StreamWriter(outputPath);

            using var csv = new CsvWriter(
                writer,
                CultureInfo.InvariantCulture);

            csv.WriteRecords(data);
        }
    }

    // Birleştirilmiş verilerin tutulacağı sınıf.
    public class MovieLensRatingWithMovie
    {
        public int UserId { get; set; }

        public int MovieId { get; set; }

        public float Rating { get; set; }

        public long Timestamp { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Genres { get; set; } = string.Empty;
    }
}
