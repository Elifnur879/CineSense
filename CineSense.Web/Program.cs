using CineSense.Data;
using CineSense.Core.Services;
using CineSense.Data.Services;
using CineSense.ML;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CineSenseDbContext>(
    o => o.UseSqlite("Data Source=cinesense.db"));

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddSingleton<IDuyguAnalizci>(
    new DuyguAnalizci(Path.Combine(AppContext.BaseDirectory, "Model", "duygu-model.zip")));
builder.Services.AddScoped<IReviewService, ReviewService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Giris";
        o.AccessDeniedPath = "/Account/Giris";
    });


builder.Services.AddControllersWithViews();

var app = builder.Build();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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
