
using System.Security.Claims;
using CineSense.Core.Entities;
using CineSense.Core.Services;
using CineSense.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _auth;

    public AccountController(IAuthService auth)
    {
        _auth = auth;
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _auth.KayitOl(model.KullaniciAdi, model.Email, model.Sifre);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata ?? "Kayıt başarısız.");
            return View(model);
        }

        // Kayıttan sonra otomatik giriş
        await OturumAc(sonuc.Kullanici!);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris() => View();

    [HttpPost]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _auth.GirisYap(model.Email, model.Sifre);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata ?? "Giriş başarısız.");
            return View(model);
        }

        await OturumAc(sonuc.Kullanici!);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task OturumAc(User user)
    {
        // Oturumda kullanılacak kullanıcı bilgileri
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.KullaniciAdi),
            new(ClaimTypes.Role, user.Rol)
        };

        // Cookie ile oturum açma
        var kimlik = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(kimlik));
    }
}
