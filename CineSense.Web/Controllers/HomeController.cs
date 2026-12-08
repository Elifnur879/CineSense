using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CineSense.Web.Models;
using CineSense.Data.Services;

namespace CineSense.Web.Controllers;

public class HomeController : Controller
{
    // Film servisi
    private readonly MovieService _movieService;

    // Constructor
    public HomeController(MovieService movieService)
    {
        _movieService = movieService;
    }

    // Ana sayfa
    public async Task<IActionResult> Index()
    {
        // Veritabanından filmleri getir
        var movies = await _movieService.GetMoviesAsync(
            null,
            null,
            null,
            null);

        // İlk 6 filmi seç
        var featuredMovies = movies
            .Take(6)
            .ToList();

        // Filmleri ana sayfaya gönder
        return View(featuredMovies);
    }

    // Gizlilik sayfası
    public IActionResult Privacy()
    {
        return View();
    }

    // Hata sayfası
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }
}