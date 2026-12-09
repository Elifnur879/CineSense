
using CineSense.Core.Entities;
using CineSense.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services;

public class ReviewService : IReviewService
{
    private readonly CineSenseDbContext _db;
    private readonly IDuyguAnalizci _duygu;

    public ReviewService(CineSenseDbContext db, IDuyguAnalizci duygu)
    {
        _db = db;
        _duygu = duygu;
    }

    public async Task<Review> YorumEkle(int userId, int movieId, string metin)
    {
        metin = metin.Trim();
        if (metin.Length == 0)
            throw new ArgumentException("Yorum boş olamaz.");
        if (metin.Length > 2000)
            throw new ArgumentException("Yorum en fazla 2000 karakter olabilir.");

        // Kaydetmeden önce yorumun duygu analizi
        var duygu = _duygu.Analiz(metin);

        var yorum = new Review
        {
            UserId = userId,
            MovieId = movieId,
            Metin = metin,
            DuyguEtiketi = duygu.Etiket,
            DuyguSkoru = duygu.Skor
        };

        _db.Reviews.Add(yorum);
        await _db.SaveChangesAsync();
        return yorum;
    }

    public async Task<bool> YorumSil(int reviewId, int userId)
    {
        // Kullanıcı sadece kendi yorumunu silebilir
        var yorum = await _db.Reviews
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.UserId == userId);
        if (yorum == null) return false;

        _db.Reviews.Remove(yorum);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<List<Review>> FilmYorumlari(int movieId)
    {
        // Kullanıcı bilgileriyle birlikte en yeni yorumdan başlayarak getir
        return _db.Reviews
            .Include(r => r.User)
            .Where(r => r.MovieId == movieId)
            .OrderByDescending(r => r.Tarih)
            .ToListAsync();
    }
}
