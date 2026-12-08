using CineSense.Core.Entities;
using CineSense.Data;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services
{
    public class MovieService
    {
        private readonly CineSenseDbContext _context;

        public MovieService(CineSenseDbContext context)
        {
            _context = context;
        }

        // Filmleri listeleme, arama ve filtreleme
        public async Task<List<Movie>> GetMoviesAsync(
            string? searchText = null,
            string? type = null,
            int? year = null,
            int? genreId = null)
        {
            var query = _context.Movies
                .Include(movie => movie.Genres)
                .AsNoTracking();

            // Büyük-küçük harf duyarsız arama
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.Trim().ToLowerInvariant();

                query = query.Where(movie =>
                    movie.Title.ToLower().Contains(search) ||
                    (movie.Description != null &&
                     movie.Description.ToLower().Contains(search)));
            }

            // Film veya dizi türüne göre filtreleme
            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(movie => movie.Type == type);
            }

            // Çıkış yılına göre filtreleme
            if (year.HasValue)
            {
                query = query.Where(movie =>
                    movie.ReleaseYear == year.Value);
            }

            // Film türüne (komedi, dram vb.) göre filtreleme
            if (genreId.HasValue)
            {
                query = query.Where(movie =>
                    movie.Genres.Any(genre =>
                        genre.Id == genreId.Value));
            }

            return await query
                .OrderBy(movie => movie.Title)
                .ToListAsync();
        }

        // Bir filmin detaylarını getirme
        public async Task<Movie?> GetMovieByIdAsync(int id)
        {
            return await _context.Movies
                .Include(movie => movie.Genres)
                .AsNoTracking()
                .FirstOrDefaultAsync(movie => movie.Id == id);
        }

        // Film türlerini listeleme
        public async Task<List<Genre>> GetGenresAsync()
        {
            return await _context.Genres
                .AsNoTracking()
                .OrderBy(genre => genre.Name)
                .ToListAsync();
        }
    }
}