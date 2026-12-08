using CineSense.Data;
using CineSense.Core.Services;
using CineSense.Data.Services;
using CineSense.ML;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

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