using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CineSense.Data.Services
{
    public class MovieEnrichmentService
    {
        private readonly CineSenseDbContext _context;
        private readonly TmdbService _tmdbService;

        public MovieEnrichmentService(
            CineSenseDbContext context,
            TmdbService tmdbService)
        {
            _context = context;
            _tmdbService = tmdbService;
        }

        public async Task EnrichMoviesAsync(
            string linksFilePath,
            string apiKey,
            int limit = 20)
        {
            if (!File.Exists(linksFilePath))
            {
                Console.WriteLine("links.csv bulunamadi!");
                return;
            }

            // İşlenen filmlerin tutulacağı yerel dosya
            string progressFile = Path.GetFullPath(
                "tmdb_processed.txt");

            // Daha önce işlenen filmleri oku
            var processedIds = new HashSet<int>();

            if (File.Exists(progressFile))
            {
                foreach (var line in File.ReadLines(progressFile))
                {
                    if (int.TryParse(line, out int id))
                    {
                        processedIds.Add(id);
                    }
                }
            }

            // MovieLens ve TMDB ID eşleştirmeleri
            var movieLinks = new Dictionary<int, int>();

            foreach (var line in File.ReadLines(linksFilePath).Skip(1))
            {
                var parts = line.Split(',');

                if (parts.Length < 3)
                    continue;

                if (int.TryParse(parts[0], out int movieLensId)
                    && int.TryParse(parts[2], out int tmdbId)
                    && tmdbId > 0)
                {
                    movieLinks[movieLensId] = tmdbId;
                }
            }

            // Eksik bilgisi bulunan filmleri getir
            var candidates = await _context.Movies
                .Where(m => m.MovieLensId.HasValue
                    && (m.PosterUrl == null
                        || m.PosterUrl == ""
                        || m.Description == null
                        || m.Description == ""
                        || m.Duration == null
                        || m.Duration <= 0))
                .OrderBy(m => m.MovieLensId)
                .ToListAsync();

            // Daha önce işlenmemiş ve TMDB ID'si olan filmler
            var pendingMovies = candidates
                .Where(m =>
                    movieLinks.ContainsKey(m.MovieLensId!.Value)
                    && !processedIds.Contains(m.MovieLensId.Value))
                .ToList();

            // Belirtilen sayıda film seç
            var movies = pendingMovies
                .Take(limit)
                .ToList();

            int updatedCount = 0;
            int notFoundCount = 0;
            int completedCount = 0;

            Console.WriteLine(
                $"Bekleyen film sayisi: {pendingMovies.Count}");

            Console.WriteLine(
                $"Bu aktarimda islenecek: {movies.Count}");

            foreach (var movie in movies)
            {
                int movieLensId = movie.MovieLensId!.Value;
                int tmdbId = movieLinks[movieLensId];

                try
                {
                    var movieInfo =
                        await _tmdbService.GetMovieDetailsAsync(
                            tmdbId, apiKey);

                    // Film TMDB'de bulunamadı
                    if (movieInfo == null)
                    {
                        notFoundCount++;

                        Console.WriteLine(
                            "Film bulunamadi: " + movie.Title);
                    }
                    else
                    {
                        // Sadece eksik bilgileri tamamla
                        if (string.IsNullOrWhiteSpace(movie.PosterUrl)
                            && !string.IsNullOrWhiteSpace(
                                movieInfo.PosterUrl))
                        {
                            movie.PosterUrl = movieInfo.PosterUrl;
                        }

                        if (string.IsNullOrWhiteSpace(movie.Description)
                            && !string.IsNullOrWhiteSpace(
                                movieInfo.Description))
                        {
                            movie.Description = movieInfo.Description;
                        }

                        if ((!movie.Duration.HasValue
                            || movie.Duration <= 0)
                            && movieInfo.Duration.HasValue)
                        {
                            movie.Duration = movieInfo.Duration;
                        }

                        // Veritabanına kaydet
                        int changes =
                            await _context.SaveChangesAsync();

                        if (changes > 0)
                            updatedCount++;
                    }

                    // Film sorgulaması tamamlandı
                    // Tekrar sorgulanmaması için ID'yi kaydet
                    await File.AppendAllTextAsync(
                        progressFile,
                        movieLensId + Environment.NewLine);

                    processedIds.Add(movieLensId);

                    completedCount++;

                    Console.WriteLine(
                        $"[{completedCount}/{movies.Count}] " +
                        movie.Title);
                }
                catch (System.Net.Http.HttpRequestException)
                {
                    Console.WriteLine(
                        "Baglanti hatasi. Aktarim durduruldu.");

                    // Film işlenmiş olarak kaydedilmez
                    // Sonraki aktarımda tekrar denenebilir
                    throw;
                }
                finally
                {
                    // API istekleri arasında bekle
                    await Task.Delay(300);
                }
            }

            Console.WriteLine("==============================");
            Console.WriteLine("AKTARIM OZETI");
            Console.WriteLine("==============================");

            Console.WriteLine(
                $"Islenen film: {completedCount}");

            Console.WriteLine(
                $"Guncellenen film: {updatedCount}");

            Console.WriteLine(
                $"Bulunamayan film: {notFoundCount}");

            Console.WriteLine(
                $"Kalan film: {pendingMovies.Count - completedCount}");

            Console.WriteLine("==============================");
        }
    }
}