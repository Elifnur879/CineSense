using CineSense.Core.Entities;
using CineSense.Data;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services
{
    public class MovieService
    {
        private readonly CineSenseDbContext _context;

        // Constructor
        public MovieService(CineSenseDbContext context)
        {
            _context = context;
        }

        // Arama ve filtreleme sorgusu
        private IQueryable<Movie> CreateMovieQuery(
            string? searchText,
            string? type,
            int? year,
            int? genreId)
        {
            var query = _context.Movies.AsNoTracking();

            // Film adına veya açıklamasına göre arama
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.Trim().ToLowerInvariant();

                query = query.Where(movie =>
                    movie.Title.ToLower().Contains(search)
                    || (movie.Description != null
                    && movie.Description.ToLower().Contains(search)));
            }

            // Film veya dizi filtresi
            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(movie =>
                    movie.Type == type);
            }

            // Çıkış yılı filtresi
            if (year.HasValue)
            {
                query = query.Where(movie =>
                    movie.ReleaseYear == year.Value);
            }

            // Kategori filtresi
            if (genreId.HasValue)
            {
                query = query.Where(movie =>
                    movie.Genres.Any(genre =>
                        genre.Id == genreId.Value));
            }

            return query;
        }

        // Filmleri listele
        public async Task<List<Movie>> GetMoviesAsync(
            string? searchText = null,
            string? type = null,
            int? year = null,
            int? genreId = null)
        {
            return await CreateMovieQuery(
                    searchText, type, year, genreId)
                .Include(movie => movie.Genres)
                .OrderBy(movie => movie.Title)
                .ThenBy(movie => movie.Id)
                .ToListAsync();
        }

        // Filmleri sayfalara bölerek getir
        public async Task<List<Movie>> GetPagedMoviesAsync(
            string? searchText = null,
            string? type = null,
            int? year = null,
            int? genreId = null,
            int page = 1,
            int pageSize = 24)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            return await CreateMovieQuery(
                    searchText, type, year, genreId)
                .Include(movie => movie.Genres)
                .OrderBy(movie => movie.Title)
                .ThenBy(movie => movie.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        // Filtrelere uygun toplam film sayısını getir
        public async Task<int> GetMovieCountAsync(
            string? searchText = null,
            string? type = null,
            int? year = null,
            int? genreId = null)
        {
            return await CreateMovieQuery(
                    searchText, type, year, genreId)
                .CountAsync();
        }

        // Ana sayfa için afişli filmlere öncelik ver
        public async Task<List<Movie>> GetFeaturedMoviesAsync(
            int count = 6)
        {
            return await _context.Movies
                .AsNoTracking()
                .Include(movie => movie.Genres)
                .OrderByDescending(movie =>
                    movie.PosterUrl != null
                    && movie.PosterUrl != "")
                .ThenBy(movie => movie.MovieLensId)
                .Take(count)
                .ToListAsync();
        }

        // ID numarasına göre film detaylarını getir
        public async Task<Movie?> GetMovieByIdAsync(int id)
        {
            return await _context.Movies
                .Include(movie => movie.Genres)
                .AsNoTracking()
                .FirstOrDefaultAsync(movie => movie.Id == id);
        }

        // Bütün film kategorilerini getir
        public async Task<List<Genre>> GetGenresAsync()
        {
            return await _context.Genres
                .AsNoTracking()
                .OrderBy(genre => genre.Name)
                .ToListAsync();
        }
    }
}