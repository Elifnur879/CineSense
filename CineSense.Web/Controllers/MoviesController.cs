using CineSense.Data.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace CineSense.Web.Controllers
{
    public class MoviesController : Controller
    {
        private readonly MovieService _movieService;
        private readonly RatingService _ratingService;

        public MoviesController(
            MovieService movieService,
            RatingService ratingService)
        {
            _movieService = movieService;
            _ratingService = ratingService;
        }

        // Film kataloğu
        public async Task<IActionResult> Index(
            string? searchText,
            string? type,
            int? year,
            int? genreId)
        {
            var movies = await _movieService.GetMoviesAsync(
                searchText,
                type,
                year,
                genreId);

            ViewBag.Genres =
                await _movieService.GetGenresAsync();

            ViewBag.SearchText = searchText;
            ViewBag.Type = type;
            ViewBag.Year = year;
            ViewBag.GenreId = genreId;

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

            // Ortalama puanı getir
            ViewBag.AverageRating =
                await _ratingService.GetAverageRatingAsync(id);

            // Puan veren kişi sayısını getir
            ViewBag.RatingCount =
                await _ratingService.GetRatingCountAsync(id);

            return View(movie);
        }

        // Puan verme işlemi
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(
            int movieId,
            int score)
        {
            // Giriş yapan kullanıcının ID'sini al
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            // Kullanıcı ID'sini int türüne dönüştür
            if (!int.TryParse(userIdText, out int userId))
            {
                return RedirectToAction(
                    "Giris", "Account");
            }

            // Puanın geçerli olup olmadığını kontrol et
            if (score < 1 || score > 5)
            {
                TempData["RatingMessage"] =
                    "Puan 1 ile 5 arasında olmalıdır.";

                return RedirectToAction(
                    "Details",
                    new { id = movieId });
            }

            // Puanı veritabanına kaydet
            bool success =
                await _ratingService.AddOrUpdateRatingAsync(
                    userId,
                    movieId,
                    score);

            if (!success)
            {
                return NotFound();
            }

            // Başarı mesajı
            TempData["RatingMessage"] =
                "Puanınız başarıyla kaydedildi.";

            // Film detay sayfasına geri dön
            return RedirectToAction(
                "Details",
                new { id = movieId });
        }
    }
}