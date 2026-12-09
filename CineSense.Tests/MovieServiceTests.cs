using CineSense.Core.Entities;
using CineSense.Data;
using CineSense.Data.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CineSense.Tests;

public class MovieServiceTests
{
    // Testler için geçici veritabanı oluşturur.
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

    // Testlerde kullanılacak örnek filmleri ekler.
    private async Task TestVerileriniEkle(CineSenseDbContext db)
    {
        var bilimKurgu = new Genre
        {
            Name = "Sci-Fi"
        };

        var animasyon = new Genre
        {
            Name = "Animation"
        };

        db.Genres.AddRange(bilimKurgu, animasyon);

        db.Movies.AddRange(
            new Movie
            {
                Title = "Inception",
                ReleaseYear = 2010,
                Type = "Film",
                Genres = new List<Genre> { bilimKurgu }
            },
            new Movie
            {
                Title = "Interstellar",
                ReleaseYear = 2014,
                Type = "Film",
                Genres = new List<Genre> { bilimKurgu }
            },
            new Movie
            {
                Title = "Toy Story",
                ReleaseYear = 1995,
                Type = "Film",
                Genres = new List<Genre> { animasyon }
            }
        );

        await db.SaveChangesAsync();
    }

    // TEST 1: Bütün filmler listeleniyor mu?
    [Fact]
    public async Task GetMoviesAsync_TumFilmleriGetirir()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var service = new MovieService(db);

        var sonuc = await service.GetMoviesAsync();

        Assert.Equal(3, sonuc.Count());
    }

    // TEST 2: Film adına göre arama çalışıyor mu?
    [Fact]
    public async Task GetMoviesAsync_FilmAdinaGoreAramaYapar()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var service = new MovieService(db);

        var sonuc = await service.GetMoviesAsync(
            searchText: "inception"
        );

        Assert.Single(sonuc);
        Assert.Equal("Inception", sonuc.First().Title);
    }

    // TEST 3: Film türüne göre filtreleme çalışıyor mu?
    [Fact]
    public async Task GetMoviesAsync_TureGoreFiltreler()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var genre = await db.Genres
            .FirstAsync(g => g.Name == "Sci-Fi");

        var service = new MovieService(db);

        var sonuc = await service.GetMoviesAsync(
            genreId: genre.Id
        );

        Assert.Equal(2, sonuc.Count());

        Assert.Contains(sonuc, m => m.Title == "Inception");
        Assert.Contains(sonuc, m => m.Title == "Interstellar");
    }

    // TEST 4: Yıla göre filtreleme çalışıyor mu?
    [Fact]
    public async Task GetMoviesAsync_YilaGoreFiltreler()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var service = new MovieService(db);

        var sonuc = await service.GetMoviesAsync(
            year: 1995
        );

        Assert.Single(sonuc);
        Assert.Equal("Toy Story", sonuc.First().Title);
    }

    // TEST 5: Sayfalama doğru çalışıyor mu?
    [Fact]
    public async Task GetPagedMoviesAsync_SayfalamaYapar()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var service = new MovieService(db);

        var birinciSayfa = await service.GetPagedMoviesAsync(
            page: 1,
            pageSize: 2
        );

        var ikinciSayfa = await service.GetPagedMoviesAsync(
            page: 2,
            pageSize: 2
        );

        Assert.Equal(2, birinciSayfa.Count());
        Assert.Single(ikinciSayfa);

        Assert.Equal("Inception", birinciSayfa.First().Title);
        Assert.Equal("Toy Story", ikinciSayfa.First().Title);
    }

    // TEST 6: Film detayları doğru getiriliyor mu?
    [Fact]
    public async Task GetMovieByIdAsync_DogruFilmiGetirir()
    {
        using var db = TestDbOlustur();

        await TestVerileriniEkle(db);

        var movie = await db.Movies
            .FirstAsync(m => m.Title == "Inception");

        var service = new MovieService(db);

        var sonuc = await service.GetMovieByIdAsync(movie.Id);

        Assert.NotNull(sonuc);
        Assert.Equal("Inception", sonuc!.Title);
        Assert.Equal(2010, sonuc.ReleaseYear);
    }
}