using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CineSense.Tests;

public class AdminServiceTests
{
    private CineSenseDbContext TestDbOlustur()
    {
        var options = new DbContextOptionsBuilder<CineSenseDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        var db = new CineSenseDbContext(options);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task FilmDuyguOzeti_OlumluYuzdesiniDogruHesaplar()
    {
        using var db = TestDbOlustur();
        var user = new User { KullaniciAdi = "testuser", Email = "test@test.com", SifreHash = "123" };
        var movie = new Movie { Title = "Inception", Type = "Film" };
        db.Users.Add(user);
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            new Review { UserId = user.Id, MovieId = movie.Id, Metin = "Harika", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.9f },
            new Review { UserId = user.Id, MovieId = movie.Id, Metin = "Müthiş", DuyguEtiketi = "Olumlu", DuyguSkoru = 0.85f },
            new Review { UserId = user.Id, MovieId = movie.Id, Metin = "Sıkıcı", DuyguEtiketi = "Olumsuz", DuyguSkoru = 0.2f }
        );
        await db.SaveChangesAsync();

        var service = new AdminService(db);
        var ozet = await service.FilmDuyguOzetiGetirAsync(movie.Id);

        Assert.NotNull(ozet);
        Assert.Equal(3, ozet!.ToplamYorum);
        Assert.Equal(2, ozet.OlumluSayisi);
        Assert.Equal(66.7, ozet.OlumluYuzdesi);
    }
}