using CineSense.Core.Entities;
using CineSense.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services;

public class AdminService : IAdminService
{
    private readonly CineSenseDbContext _db;

    public AdminService(CineSenseDbContext db)
    {
        _db = db;
    }

    public async Task<AdminOzetDto> OzetGetirAsync()
    {
        var yorumlar = await _db.Reviews.ToListAsync();
        var filmler = await _db.Movies.Include(m => m.Ratings).ToListAsync();

        int olumlu = yorumlar.Count(r =>
            r.DuyguEtiketi.Equals("Olumlu", StringComparison.OrdinalIgnoreCase) ||
            r.DuyguEtiketi.Equals("Pozitif", StringComparison.OrdinalIgnoreCase));
        int olumsuz = yorumlar.Count - olumlu;

        var filmOzetleri = filmler
            .Select(m =>
            {
                var filmYorumlari = yorumlar.Where(r => r.MovieId == m.Id).ToList();
                int fOlumlu = filmYorumlari.Count(r =>
                    r.DuyguEtiketi.Equals("Olumlu", StringComparison.OrdinalIgnoreCase) ||
                    r.DuyguEtiketi.Equals("Pozitif", StringComparison.OrdinalIgnoreCase));
                int toplam = filmYorumlari.Count;

                return new FilmDuyguOzetiDto
                {
                    MovieId = m.Id,
                    FilmAdi = m.Title,
                    ToplamYorum = toplam,
                    OlumluSayisi = fOlumlu,
                    OlumsuzSayisi = toplam - fOlumlu,
                    OlumluYuzdesi = toplam > 0 ? Math.Round((double)fOlumlu / toplam * 100, 1) : 0,
                    OrtalamaPuan = m.Ratings.Any() ? Math.Round(m.Ratings.Average(rt => rt.Score), 2) : 0
                };
            })
            .Where(x => x.ToplamYorum > 0)
            .OrderByDescending(x => x.ToplamYorum)
            .Take(10)
            .ToList();

        return new AdminOzetDto
        {
            ToplamKullanici = await _db.Users.CountAsync(),
            ToplamFilm = filmler.Count,
            ToplamYorum = yorumlar.Count,
            ToplamPuan = await _db.Ratings.CountAsync(),
            OlumluYorumSayisi = olumlu,
            OlumsuzYorumSayisi = olumsuz,
            GenelOlumluOrani = yorumlar.Count > 0 ? Math.Round((double)olumlu / yorumlar.Count * 100, 1) : 0,
            FilmOzetleri = filmOzetleri,
            ModelGecmisi = await _db.ModelSurumleri
                .OrderByDescending(m => m.EgitimTarihi)
                .Take(10)
                .ToListAsync(),
            SonLoglar = await _db.SistemLoglari
                .OrderByDescending(l => l.Tarih)
                .Take(20)
                .ToListAsync()
        };
    }

    public async Task<FilmDuyguOzetiDto?> FilmDuyguOzetiGetirAsync(int movieId)
    {
        var film = await _db.Movies.Include(m => m.Ratings)
            .FirstOrDefaultAsync(m => m.Id == movieId);
        if (film == null) return null;

        var yorumlar = await _db.Reviews.Where(r => r.MovieId == movieId).ToListAsync();
        int olumlu = yorumlar.Count(r =>
            r.DuyguEtiketi.Equals("Olumlu", StringComparison.OrdinalIgnoreCase) ||
            r.DuyguEtiketi.Equals("Pozitif", StringComparison.OrdinalIgnoreCase));

        return new FilmDuyguOzetiDto
        {
            MovieId = film.Id,
            FilmAdi = film.Title,
            ToplamYorum = yorumlar.Count,
            OlumluSayisi = olumlu,
            OlumsuzSayisi = yorumlar.Count - olumlu,
            OlumluYuzdesi = yorumlar.Count > 0 ? Math.Round((double)olumlu / yorumlar.Count * 100, 1) : 0,
            OrtalamaPuan = film.Ratings.Any() ? Math.Round(film.Ratings.Average(r => r.Score), 2) : 0
        };
    }

    public async Task LogEkleAsync(string seviye, string islem, string mesaj)
    {
        _db.SistemLoglari.Add(new SistemLog
        {
            Seviye = seviye,
            Islem = islem,
            Mesaj = mesaj,
            Tarih = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task ModelSurumuKaydetAsync(ModelSurumu surum)
    {
        _db.ModelSurumleri.Add(surum);
        await _db.SaveChangesAsync();
    }
}