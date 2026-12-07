
using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.ML.DataPreparation;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services
{
    public class MovieLensImportService
    {
        private readonly CineSenseDbContext _context;

        public MovieLensImportService(CineSenseDbContext context)
        {
            _context = context;
        }

        public async Task ImportMoviesAsync(string filePath)
        {
            var movieReader = new MovieLensMovieReader();
            var genreHelper = new MovieLensGenreHelper();

            var movieLensMovies = movieReader.ReadMovies(filePath);

            // Mevcut filmleri ve türleri belleğe al.
            var existingMovieIds = await _context.Movies
                .Where(movie => movie.MovieLensId != null)
                .Select(movie => movie.MovieLensId!.Value)
                .ToListAsync();

            var genres = await _context.Genres.ToListAsync();

            foreach (var movieLensMovie in movieLensMovies)
            {
                // Daha önce aktarılmış filmi tekrar ekleme.
                if (existingMovieIds.Contains(movieLensMovie.MovieId))
                    continue;

                var movieGenres = new List<Genre>();

                foreach (var genreName in genreHelper.SplitGenres(movieLensMovie.Genres))
                {
                    var genre = genres.FirstOrDefault(
                        item => item.Name == genreName);

                    if (genre == null)
                    {
                        genre = new Genre { Name = genreName };
                        genres.Add(genre);
                    }

                    movieGenres.Add(genre);
                }

                // Film yılını başlıktan çıkar.
                int? releaseYear = null;
                var yearMatch = System.Text.RegularExpressions.Regex.Match(
                    movieLensMovie.Title, @"\((\d{4})\)\s*$");

                if (yearMatch.Success)
                {
                    releaseYear = int.Parse(yearMatch.Groups[1].Value);
                }

                var movie = new Movie
                {
                    MovieLensId = movieLensMovie.MovieId,
                    Title = movieLensMovie.Title,
                    ReleaseYear = releaseYear,
                    Type = "Film",
                    Genres = movieGenres
                };

                _context.Movies.Add(movie);
                existingMovieIds.Add(movieLensMovie.MovieId);
            }

            await _context.SaveChangesAsync();
        }
    }
}
