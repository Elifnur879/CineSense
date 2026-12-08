using System.Security.Claims;
using CineSense.Core.Services;
using CineSense.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

public class YorumController : Controller
{
    private readonly IReviewService _yorumlar;

    public YorumController(IReviewService yorumlar)
    {
        _yorumlar = yorumlar;
    }

    // /Yorum/Film/1 -> 1 numaralı filmin yorumları
    [HttpGet]
    public async Task<IActionResult> Film(int id)
    {
        var model = new FilmYorumlariViewModel
        {
            MovieId = id,
            Yorumlar = await _yorumlar.FilmYorumlari(id)
        };
        return View(model);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Ekle(YorumEkleViewModel model)
    {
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

    private int KullaniciId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
