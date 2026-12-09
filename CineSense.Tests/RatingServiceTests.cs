using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CineSense.Tests;

public class RatingServiceTests
{
    // Geçici test veritabanı oluşturur.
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

    // Test için iki kullanıcı ve bir film oluşturur.
    private async Task<(User, User, Movie)> TestVerileriniEkle(
        CineSenseDbContext db)
    {
        var user1 = new User
        {
            KullaniciAdi = "testuser1",
            Email = "test1@test.com",
            SifreHash = "123"
        };

        var user2 = new User
        {
            KullaniciAdi = "testuser2",
            Email = "test2@test.com",
            SifreHash = "456"
        };

        var movie = new Movie
        {
            Title = "Inception",
            ReleaseYear = 2010,
            Type = "Film"
        };

        db.Users.AddRange(user1, user2);
        db.Movies.Add(movie);

        await db.SaveChangesAsync();

        return (user1, user2, movie);
    }

    // TEST 1: Geçerli puan kaydediliyor mu?
    [Fact]
    public async Task AddOrUpdateRatingAsync_PuanKaydeder()
    {
        using var db = TestDbOlustur();

        var (user1, user2, movie) =
            await TestVerileriniEkle(db);

        var service = new RatingService(db);

        var sonuc = await service.AddOrUpdateRatingAsync(
            user1.Id,
            movie.Id,
            5
        );

        Assert.True(sonuc);

        var rating = await db.Ratings.SingleAsync();

        Assert.Equal(5, rating.Score);
        Assert.Equal(user1.Id, rating.UserId);
        Assert.Equal(movie.Id, rating.MovieId);
    }

    // TEST 2: Geçersiz puanlar reddediliyor mu?
    [Fact]
    public async Task AddOrUpdateRatingAsync_GecersizPuaniReddeder()
    {
        using var db = TestDbOlustur();

        var (user1, user2, movie) =
            await TestVerileriniEkle(db);

        var service = new RatingService(db);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddOrUpdateRatingAsync(
                user1.Id,
                movie.Id,
                0
            )
        );

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddOrUpdateRatingAsync(
                user1.Id,
                movie.Id,
                6
            )
        );

        Assert.Empty(await db.Ratings.ToListAsync());
    }

    // TEST 3: Kullanıcının mevcut puanı güncelleniyor mu?
    [Fact]
    public async Task AddOrUpdateRatingAsync_MevcutPuaniGunceller()
    {
        using var db = TestDbOlustur();

        var (user1, user2, movie) =
            await TestVerileriniEkle(db);

        var service = new RatingService(db);

        await service.AddOrUpdateRatingAsync(
            user1.Id,
            movie.Id,
            5
        );

        await service.AddOrUpdateRatingAsync(
            user1.Id,
            movie.Id,
            3
        );

        var ratings = await db.Ratings.ToListAsync();

        Assert.Single(ratings);
        Assert.Equal(3, ratings.First().Score);
    }

    // TEST 4: Ortalama puan ve puan sayısı doğru mu?
    [Fact]
    public async Task GetAverageRatingAsync_DogruOrtalamaHesaplar()
    {
        using var db = TestDbOlustur();

        var (user1, user2, movie) =
            await TestVerileriniEkle(db);

        var service = new RatingService(db);

        await service.AddOrUpdateRatingAsync(
            user1.Id,
            movie.Id,
            5
        );

        await service.AddOrUpdateRatingAsync(
            user2.Id,
            movie.Id,
            3
        );

        double ortalama =
            await service.GetAverageRatingAsync(movie.Id);

        int puanSayisi =
            await service.GetRatingCountAsync(movie.Id);

        Assert.Equal(4.0, ortalama);
        Assert.Equal(2, puanSayisi);
    }
}