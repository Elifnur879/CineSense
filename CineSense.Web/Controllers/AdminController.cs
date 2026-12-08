using CineSense.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Not: Canlıya alırken [Authorize(Roles = "Admin")] ekleyebilirsiniz.
public class AdminController : Controller
{
    private readonly IAdminService _adminService;
    private readonly IModelEgitimService _egitimService;

    public AdminController(IAdminService adminService, IModelEgitimService egitimService)
    {
        _adminService = adminService;
        _egitimService = egitimService;
    }

    public async Task<IActionResult> Index()
    {
        var ozet = await _adminService.OzetGetirAsync();
        return View(ozet);
    }

    [HttpPost]
    public async Task<IActionResult> DuyguModeliniEgit()
    {
        try
        {
            string csvYolu = Path.Combine(
                Directory.GetCurrentDirectory(), "..", "CineSense.Trainer", "film-yorumlari.csv");
            string modelYolu = Path.Combine(
                AppContext.BaseDirectory, "Model", "duygu-model.zip");

            var yeniSurum = _egitimService.DuyguModeliniYenidenEgit(csvYolu, modelYolu);

            await _adminService.ModelSurumuKaydetAsync(yeniSurum);
            await _adminService.LogEkleAsync(
                "Bilgi",
                "ModelEgitimi",
                $"Duygu modeli yeniden eğitildi ({yeniSurum.Surum}). Accuracy: %{yeniSurum.Accuracy}, F1: %{yeniSurum.F1Skoru}");

            TempData["Basari"] = $"Model başarıyla eğitildi! Accuracy: %{yeniSurum.Accuracy} | F1: %{yeniSurum.F1Skoru}";
        }
        catch (Exception ex)
        {
            await _adminService.LogEkleAsync("Hata", "ModelEgitimi", ex.Message);
            TempData["Hata"] = "Eğitim sırasında hata oluştu: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // Film detay sayfasının AJAX veya doğrudan çağırabileceği JSON özet API'si
    [HttpGet("/api/admin/film-ozet/{movieId}")]
    public async Task<IActionResult> FilmOzetiApi(int movieId)
    {
        var ozet = await _adminService.FilmDuyguOzetiGetirAsync(movieId);
        if (ozet == null) return NotFound();
        return Ok(ozet);
    }
}