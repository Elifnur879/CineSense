using System;
using System.IO;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensMovieTest
    {
        public void Test()
        {
            string filePath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "MovieLens",
                "movies.csv");

            var reader = new MovieLensMovieReader();

            var movies = reader.ReadMovies(filePath);

            Console.WriteLine("Toplam film sayısı: " + movies.Count);

            Console.WriteLine("\nİlk 5 film:");

            foreach (var movie in movies.Take(5))
            {
                Console.WriteLine(
                    $"ID: {movie.MovieId}, " +
                    $"Film: {movie.Title}, " +
                    $"Tür: {movie.Genres}");
            }
        }
    }
}
