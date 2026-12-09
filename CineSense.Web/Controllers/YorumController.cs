using System.Security.Claims;
using CineSense.Core.Services;
using CineSense.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CineSense.Data;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Web.Controllers;

public class YorumController : Controller
{
    private readonly IReviewService _yorumlar;
    private readonly CineSenseDbContext _db;

    public YorumController(
        IReviewService yorumlar,
        CineSenseDbContext db)
    {
        _yorumlar = yorumlar;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Film(int id)
    {
        var film = await _db.Movies.FindAsync(id);

        if (film == null)
            return NotFound();

        var model = new FilmYorumlariViewModel
        {
            MovieId = film.Id,
            FilmAdi = film.Title,
            Yorumlar = await _yorumlar.FilmYorumlari(id)
        };

        return View(model);
    }

    // Yorum eklemek için giriş yapmış olmak gerekiyor
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Ekle(YorumEkleViewModel model)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == model.MovieId))
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Yorum boş olamaz ve en fazla 2000 karakter olabilir.";
            return RedirectToAction(nameof(Film), new { id = model.MovieId });
        }

        try
        {
            await _yorumlar.YorumEkle(KullaniciId(), model.MovieId, model.Metin);
        }
        catch (ArgumentException ex)
        {
            TempData["Hata"] = ex.Message;
        }

        return RedirectToAction(nameof(Film), new { id = model.MovieId });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Sil(int id, int movieId)
    {
        await _yorumlar.YorumSil(id, KullaniciId());
        return RedirectToAction(nameof(Film), new { id = movieId });
    }

    // Giriş yapan kullanıcının ID'sini oturumdan al
    private int KullaniciId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
