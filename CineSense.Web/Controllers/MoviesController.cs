using CineSense.Data.Services;
using CineSense.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace CineSense.Web.Controllers
{
    public class MoviesController : Controller
    {
        private readonly MovieService _movieService;
        private readonly RatingService _ratingService;
        private readonly IReviewService _reviewService;

        public MoviesController(
            MovieService movieService,
            RatingService ratingService,
            IReviewService reviewService)
        {
            _movieService = movieService;
            _ratingService = ratingService;
            _reviewService = reviewService;
        }

        // Film kataloğu ve sayfalama
        public async Task<IActionResult> Index(
            string? searchText,
            string? type,
            int? year,
            int? genreId,
            int page = 1)
        {
            // Her sayfada 24 film gösterilecek
            int pageSize = 24;

            // Filtrelere uyan toplam film sayısı
            int totalMovies = await _movieService.GetMovieCountAsync(
                searchText, type, year, genreId);

            // Toplam sayfa sayısını hesapla
            int totalPages = Math.Max(1,
                (int)Math.Ceiling((double)totalMovies / pageSize));

            // Geçersiz sayfa numaralarını engelle
            page = Math.Clamp(page, 1, totalPages);

            // Sadece ilgili sayfanın filmlerini getir
            var movies = await _movieService.GetPagedMoviesAsync(
                searchText, type, year, genreId, page, pageSize);

            // Kategorileri getir
            ViewBag.Genres = await _movieService.GetGenresAsync();

            // Arama ve filtre bilgilerini koru
            ViewBag.SearchText = searchText;
            ViewBag.Type = type;
            ViewBag.Year = year;
            ViewBag.GenreId = genreId;

            // Sayfalama bilgilerini arayüze gönder
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalMovies = totalMovies;
            ViewBag.PageSize = pageSize;

            return View(movies);
        }

        // Film detay sayfası
        public async Task<IActionResult> Details(int id)
        {
            var movie =
                await _movieService.GetMovieByIdAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            // Puan bilgilerini getir
            ViewBag.AverageRating =
                await _ratingService.GetAverageRatingAsync(id);

            ViewBag.RatingCount =
                await _ratingService.GetRatingCountAsync(id);

            // Filme ait yorumları getir
            var yorumlar =
                await _reviewService.FilmYorumlari(id);

            ViewBag.Yorumlar = yorumlar;

            // Yorumların duygu dağılımını hesapla
            ViewBag.ToplamYorum = yorumlar.Count;

            ViewBag.OlumluYorum = yorumlar.Count(
                y => y.DuyguEtiketi == "Olumlu");

            ViewBag.OlumsuzYorum = yorumlar.Count(
                y => y.DuyguEtiketi == "Olumsuz");

            ViewBag.NotrYorum = yorumlar.Count(
                y => y.DuyguEtiketi == "Nötr");

            return View(movie);
        }

        // Puan verme işlemi
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(
            int movieId, int score)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdText, out int userId))
            {
                return RedirectToAction("Giris", "Account");
            }

            if (score < 1 || score > 5)
            {
                TempData["RatingMessage"] =
                    "Puan 1 ile 5 arasında olmalıdır.";

                return RedirectToAction(
                    "Details", new { id = movieId });
            }

            bool success =
                await _ratingService.AddOrUpdateRatingAsync(
                    userId, movieId, score);

            if (!success)
            {
                return NotFound();
            }

            TempData["RatingMessage"] =
                "Puanınız başarıyla kaydedildi.";

            return RedirectToAction(
                "Details", new { id = movieId });
        }

        // Yorum ekleme işlemi
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> YorumEkle(
            int movieId, string metin)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdText, out int userId))
            {
                return RedirectToAction("Giris", "Account");
            }

            // Filmin mevcut olduğunu kontrol et
            var movie =
                await _movieService.GetMovieByIdAsync(movieId);

            if (movie == null)
            {
                return NotFound();
            }

            // Boş yorumları engelle
            if (string.IsNullOrWhiteSpace(metin))
            {
                TempData["ReviewMessage"] =
                    "Yorum boş olamaz.";

                return RedirectToAction(
                    "Details", new { id = movieId });
            }

            try
            {
                // Yorum servisi duygu analizi yapar
                // ve yorumu veritabanına kaydeder
                var yorum = await _reviewService.YorumEkle(
                    userId, movieId, metin);

                TempData["ReviewMessage"] =
                    "Yorumunuz kaydedildi. Duygu: "
                    + yorum.DuyguEtiketi;
            }
            catch (ArgumentException ex)
            {
                TempData["ReviewMessage"] = ex.Message;
            }

            return RedirectToAction(
                "Details", new { id = movieId });
        }

        // Yorum silme işlemi
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> YorumSil(
            int movieId, int reviewId)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdText, out int userId))
            {
                return RedirectToAction("Giris", "Account");
            }

            // Yorumun ilgili filme ait olduğunu kontrol et
            var yorumlar =
                await _reviewService.FilmYorumlari(movieId);

            if (!yorumlar.Any(y => y.Id == reviewId))
            {
                return NotFound();
            }

            // Kullanıcı yalnızca kendi yorumunu silebilir
            bool silindi = await _reviewService.YorumSil(
                reviewId, userId);

            if (silindi)
            {
                TempData["ReviewMessage"] =
                    "Yorumunuz silindi.";
            }
            else
            {
                TempData["ReviewMessage"] =
                    "Bu yorumu silemezsiniz.";
            }

            return RedirectToAction(
                "Details", new { id = movieId });
        }
    }
}