
using CsvHelper;
using System.Globalization;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensMovieReader
    {
        // Film bilgilerini CSV dosyasından okur.
        public List<MovieLensMovie> ReadMovies(string filePath)
        {
            using var reader = new StreamReader(filePath);

            using var csv = new CsvReader(
                reader,
                CultureInfo.InvariantCulture);

            var movies = csv
                .GetRecords<MovieLensMovie>()
                .ToList();

            return movies;
        }

        // Toplam film sayısını döndürür.
        public int GetMovieCount(string filePath)
        {
            var movies = ReadMovies(filePath);

            return movies.Count;
        }
    }
}

