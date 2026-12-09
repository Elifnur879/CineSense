using CineSense.Data;
using CineSense.Core.Services;
using CineSense.Data.Services;
using CineSense.ML;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;

// TMDB aktarım komutu kontrolü
bool importTmdb = args.Contains("--import-tmdb");

// Özel komutu ASP.NET Core argümanlarından çıkar
var webArgs = args
    .Where(arg => arg != "--import-tmdb")
    .ToArray();

var builder = WebApplication.CreateBuilder(webArgs);

// Veritabanı bağlantısı
builder.Services.AddDbContext<CineSenseDbContext>(
    o => o.UseSqlite("Data Source=cinesense.db"));

// Kişi 1 - Kullanıcı ve yorum servisleri
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddSingleton<IDuyguAnalizci>(
    new DuyguAnalizci(
        Path.Combine(
            AppContext.BaseDirectory,
            "Model",
            "duygu-model.zip")));

builder.Services.AddScoped<IReviewService, ReviewService>();

// Kişi 2 - Film ve puanlama servisleri
builder.Services.AddScoped<MovieService>();
builder.Services.AddScoped<RatingService>();
builder.Services.AddScoped<MovieLensImportService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IModelEgitimService, ModelEgitimService>();

// Kişi 3 - Öneri motoru ve izleme listesi
builder.Services.AddSingleton<OneriAyarlari>();
builder.Services.AddSingleton<OneriModelDeposu>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IWatchlistService, WatchlistService>();

// Kişi 2 - TMDB servisleri
builder.Services.AddHttpClient<TmdbService>();
builder.Services.AddScoped<MovieEnrichmentService>();

// API anahtarının standart HttpClient loglarında
// görünmesini engelle
builder.Logging.AddFilter(
    "System.Net.Http.HttpClient.TmdbService",
    LogLevel.None);

// Kullanıcı giriş sistemi
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Giris";
        o.AccessDeniedPath = "/Account/Giris";
    });

builder.Services.AddControllersWithViews();

var app = builder.Build();

// MovieLens filmlerini veritabanına aktar
using (var scope = app.Services.CreateScope())
{
    var importer = scope.ServiceProvider
        .GetRequiredService<MovieLensImportService>();

    string movieFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "MovieLens",
        "movies.csv");

    if (File.Exists(movieFilePath))
    {
        await importer.ImportMoviesAsync(movieFilePath);

        var db = scope.ServiceProvider
            .GetRequiredService<CineSenseDbContext>();

        int movieCount = await db.Movies
            .CountAsync(m => m.MovieLensId != null);

        int genreCount = await db.Genres.CountAsync();

        Console.WriteLine(
            "Aktarılan MovieLens film sayısı: " + movieCount);

        Console.WriteLine(
            "Toplam tür sayısı: " + genreCount);

        Console.WriteLine(
            "MovieLens film aktarımı tamamlandı.");
    }
    else
    {
        Console.WriteLine("movies.csv dosyası bulunamadı!");
    }
}

// Kişi 2 - Bağımsız TMDB veri aktarımı
if (importTmdb)
{
    using var enrichmentScope = app.Services.CreateScope();

    var enrichmentService = enrichmentScope.ServiceProvider
        .GetRequiredService<MovieEnrichmentService>();

    // API anahtarını güvenli ayarlardan al
    string? apiKey = app.Configuration["TMDB:ApiKey"];

    // MovieLens ve TMDB eşleştirme dosyası
    string linksFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "MovieLens",
        "links.csv");

    if (string.IsNullOrWhiteSpace(apiKey))
    {
        Console.WriteLine("TMDB API anahtari bulunamadi.");
        Environment.ExitCode = 1;
        return;
    }

    if (!File.Exists(linksFilePath))
    {
        Console.WriteLine("links.csv dosyasi bulunamadi.");
        Environment.ExitCode = 1;
        return;
    }

    Console.WriteLine("==============================");
    Console.WriteLine("TMDB TOPLU VERI AKTARIMI");
    Console.WriteLine("==============================");

    try
    {
        // En fazla 100 eksik filmi güncelle
        await enrichmentService.EnrichMoviesAsync(
            linksFilePath,
            apiKey,
            500);

        Console.WriteLine("==============================");
        Console.WriteLine("TMDB aktarim islemi sona erdi.");
        Console.WriteLine("==============================");
    }
    catch (Exception)
    {
        Console.WriteLine(
            "TMDB aktarimi sirasinda hata olustu.");

        Environment.ExitCode = 1;
    }

    // Aktarım bittikten sonra siteyi başlatma
    return;
}

// Hata yönetimi
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();