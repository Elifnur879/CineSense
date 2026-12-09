using System.Security.Claims;
using CineSense.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.ViewComponents;

// Kişi 3 - Film detay sayfasında "İzleme listesine ekle / çıkar" butonu.
// Kullanım: @await Component.InvokeAsync("IzlemeListesiButonu", new { movieId = Model.Id })
public class IzlemeListesiButonuViewComponent : ViewComponent
{
    private readonly IWatchlistService _liste;

    public IzlemeListesiButonuViewComponent(IWatchlistService liste)
    {
        _liste = liste;
    }

    public async Task<IViewComponentResult> InvokeAsync(int movieId)
    {
        var model = new IzlemeListesiButonuModel { MovieId = movieId };

        var kullanici = HttpContext.User;
        if (kullanici.Identity?.IsAuthenticated == true &&
            int.TryParse(kullanici.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            model.GirisYapildi = true;
            model.Listede = await _liste.ListedeMiAsync(userId, movieId);
        }

        model.DonusAdresi = HttpContext.Request.Path + HttpContext.Request.QueryString;
        return View(model);
    }
}

public class IzlemeListesiButonuModel
{
    public int MovieId { get; set; }
    public bool GirisYapildi { get; set; }
    public bool Listede { get; set; }
    public string DonusAdresi { get; set; } = "/";
}
