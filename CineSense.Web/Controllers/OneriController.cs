using System.Security.Claims;
using CineSense.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Kişi 3 - "Sana önerilenler" sayfası ve API'si
[Authorize]
public class OneriController : Controller
{
    private readonly IRecommendationService _oneriler;

    public OneriController(IRecommendationService oneriler)
    {
        _oneriler = oneriler;
    }

    // /Oneri
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!KullaniciIdAl(out int userId))
            return RedirectToAction("Giris", "Account");

        var sonuc = await _oneriler.OnerileriGetirAsync(userId, 12);
        return View(sonuc);
    }

    // GET /api/oneriler?adet=10  → giriş yapmış kullanıcının önerileri (JSON)
    [HttpGet("/api/oneriler")]
    public async Task<IActionResult> OnerilerApi(int adet = 10)
    {
        if (!KullaniciIdAl(out int userId))
            return Unauthorized();

        var sonuc = await _oneriler.OnerileriGetirAsync(userId, adet);
        return Ok(sonuc);
    }

    // Öneri modelini yeniden eğitir (sadece yönetici)
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModeliEgit()
    {
        try
        {
            var surum = await _oneriler.ModeliEgitAsync();
            TempData["OneriMesaj"] =
                $"Öneri modeli eğitildi ({surum.Surum}). RMSE: {surum.Rmse}, MAE: {surum.Mae}, Veri: {surum.VeriSayisi}";
        }
        catch (InvalidOperationException ex)
        {
            TempData["OneriHata"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool KullaniciIdAl(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
