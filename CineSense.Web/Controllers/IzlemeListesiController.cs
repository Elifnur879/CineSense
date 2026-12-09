using System.Security.Claims;
using CineSense.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Kişi 3 - İzleme listesi sayfası ve işlemleri
[Authorize]
public class IzlemeListesiController : Controller
{
    private readonly IWatchlistService _liste;

    public IzlemeListesiController(IWatchlistService liste)
    {
        _liste = liste;
    }

    // /IzlemeListesi
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!KullaniciIdAl(out int userId))
            return RedirectToAction("Giris", "Account");

        var liste = await _liste.ListeleAsync(userId);
        return View(liste);
    }

    // GET /api/izleme-listesi → giriş yapmış kullanıcının listesi (JSON)
    [HttpGet("/api/izleme-listesi")]
    public async Task<IActionResult> ListeApi()
    {
        if (!KullaniciIdAl(out int userId))
            return Unauthorized();

        var liste = await _liste.ListeleAsync(userId);

        return Ok(liste.Select(w => new
        {
            w.MovieId,
            Baslik = w.Movie?.Title ?? "",
            Tur = w.Movie?.Type ?? "",
            CikisYili = w.Movie?.ReleaseYear,
            PosterUrl = w.Movie?.PosterUrl,
            w.Izlendi,
            w.EklenmeTarihi
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int movieId, string? returnUrl)
    {
        if (!KullaniciIdAl(out int userId))
            return RedirectToAction("Giris", "Account");

        bool basarili = await _liste.EkleAsync(userId, movieId);
        TempData["IzlemeMesaj"] = basarili
            ? "Yapım izleme listene eklendi."
            : "Yapım bulunamadı.";

        return GeriDon(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikar(int movieId, string? returnUrl)
    {
        if (!KullaniciIdAl(out int userId))
            return RedirectToAction("Giris", "Account");

        await _liste.CikarAsync(userId, movieId);
        TempData["IzlemeMesaj"] = "Yapım izleme listenden çıkarıldı.";

        return GeriDon(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Izlendi(int movieId, bool izlendi, string? returnUrl)
    {
        if (!KullaniciIdAl(out int userId))
            return RedirectToAction("Giris", "Account");

        await _liste.IzlendiIsaretleAsync(userId, movieId, izlendi);

        return GeriDon(returnUrl);
    }

    // Sadece site içi adreslere geri dön (açık yönlendirme açığını engeller)
    private IActionResult GeriDon(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    private bool KullaniciIdAl(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
