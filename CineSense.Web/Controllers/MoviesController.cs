
using CineSense.Data.Services;
using Microsoft.AspNetCore.Mvc;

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
            // Filmleri getir
            var movies = await _movieService.GetMoviesAsync(
                searchText,
                type,
                year,
                genreId);

            // Tür listesini sayfaya gönder
            ViewBag.Genres = await _movieService.GetGenresAsync();

            // Arama ve filtreleme değerlerini koru
            ViewBag.SearchText = searchText;
            ViewBag.Type = type;
            ViewBag.Year = year;
            ViewBag.GenreId = genreId;

            return View(movies);
        }

        // Film detay sayfası
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _movieService.GetMovieByIdAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            // Ortalama puanı getir
            ViewBag.AverageRating =
                await _ratingService.GetAverageRatingAsync(id);

            // Puan sayısını getir
            ViewBag.RatingCount =
                await _ratingService.GetRatingCountAsync(id);

            return View(movie);
        }

        // Puan verme işlemi
        [HttpPost]
        public IActionResult Rate(int movieId, int score)
        {
            TempData["RatingMessage"] =
                "Puan verebilmek için önce kullanıcı girişi yapılmalıdır.";

            return RedirectToAction(
                "Details",
                new { id = movieId });
        }
    }
}
