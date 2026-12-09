using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CineSense.Web.Models;
using CineSense.Data.Services;

namespace CineSense.Web.Controllers;

public class HomeController : Controller
{
    private readonly MovieService _movieService;

    public HomeController(MovieService movieService)
    {
        _movieService = movieService;
    }

    // Ana sayfaya 6 film getir
    public async Task<IActionResult> Index()
    {
        var featuredMovies =
            await _movieService.GetFeaturedMoviesAsync(6);

        return View(featuredMovies);
    }

    public IActionResult Privacy()
    {
        return View();
    }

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