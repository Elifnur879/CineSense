using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace CineSense.Data.Services
{
    public class TmdbService
    {
        private readonly HttpClient _httpClient;

        // Maksimum deneme sayısı
        private const int MaxAttempts = 3;

        public TmdbService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Film bilgilerini getir
        public async Task<TmdbMovieInfo?> GetMovieDetailsAsync(
            int tmdbId,
            string apiKey)
        {
            // Önce Türkçe bilgileri getir
            var movie = await GetMovieByLanguageAsync(
                tmdbId, apiKey, "tr-TR");

            if (movie == null)
                return null;

            // Eksik bilgi varsa İngilizce olarak sorgula
            if (string.IsNullOrWhiteSpace(movie.Description)
                || string.IsNullOrWhiteSpace(movie.PosterUrl)
                || !movie.Duration.HasValue)
            {
                var englishMovie = await GetMovieByLanguageAsync(
                    tmdbId, apiKey, "en-US");

                if (englishMovie != null)
                {
                    if (string.IsNullOrWhiteSpace(movie.Description))
                        movie.Description = englishMovie.Description;

                    if (string.IsNullOrWhiteSpace(movie.PosterUrl))
                        movie.PosterUrl = englishMovie.PosterUrl;

                    if (!movie.Duration.HasValue)
                        movie.Duration = englishMovie.Duration;
                }
            }

            return movie;
        }

        // Belirtilen dilde film bilgilerini getir
        private async Task<TmdbMovieInfo?> GetMovieByLanguageAsync(
            int tmdbId,
            string apiKey,
            string language)
        {
            string url =
                $"https://api.themoviedb.org/3/movie/{tmdbId}" +
                $"?api_key={Uri.EscapeDataString(apiKey)}" +
                $"&language={language}";

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                using var response =
                    await _httpClient.GetAsync(url);

                // Film bulunamadı
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                // API anahtarı veya erişim hatası
                if (response.StatusCode == HttpStatusCode.Unauthorized
                    || response.StatusCode == HttpStatusCode.Forbidden)
                {
                    throw new InvalidOperationException(
                        "TMDB API anahtari veya erisim yetkisi gecersiz.");
                }

                // Çok fazla istek veya sunucu hatası
                if ((int)response.StatusCode == 429
                    || (int)response.StatusCode >= 500)
                {
                    if (attempt == MaxAttempts)
                    {
                        throw new InvalidOperationException(
                            "TMDB tekrar deneme sinirina ulasildi.");
                    }

                    // Sunucunun önerdiği bekleme süresi
                    TimeSpan delay =
                        response.Headers.RetryAfter?.Delta
                        ?? (response.Headers.RetryAfter?.Date
                            - DateTimeOffset.UtcNow)
                        ?? TimeSpan.FromSeconds(5 * attempt);

                    if (delay < TimeSpan.Zero)
                        delay = TimeSpan.Zero;

                    Console.WriteLine(
                        $"TMDB bekleniyor. Deneme: {attempt}");

                    await Task.Delay(delay);

                    continue;
                }

                // Diğer başarısız istekler
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"TMDB HTTP hatasi: {(int)response.StatusCode}");
                }

                // JSON verisini oku
                string json =
                    await response.Content.ReadAsStringAsync();

                using var document = JsonDocument.Parse(json);

                var root = document.RootElement;

                string? posterPath = null;
                string? description = null;
                int? duration = null;

                // Poster bilgisi
                if (root.TryGetProperty("poster_path", out var poster)
                    && poster.ValueKind == JsonValueKind.String)
                {
                    posterPath = poster.GetString();
                }

                // Film açıklaması
                if (root.TryGetProperty("overview", out var overview)
                    && overview.ValueKind == JsonValueKind.String)
                {
                    description = overview.GetString();
                }

                // Film süresi
                if (root.TryGetProperty("runtime", out var runtime)
                    && runtime.ValueKind == JsonValueKind.Number)
                {
                    int minutes = runtime.GetInt32();

                    if (minutes > 0)
                        duration = minutes;
                }

                return new TmdbMovieInfo
                {
                    PosterUrl =
                        string.IsNullOrWhiteSpace(posterPath)
                        ? null
                        : $"https://image.tmdb.org/t/p/w500{posterPath}",

                    Description = description,

                    Duration = duration
                };
            }

            throw new InvalidOperationException(
                "TMDB istegi tamamlanamadi.");
        }
    }

    // TMDB film bilgilerini tutan sınıf
    public class TmdbMovieInfo
    {
        public string? PosterUrl { get; set; }

        public string? Description { get; set; }

        public int? Duration { get; set; }
    }
}