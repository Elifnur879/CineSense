using CineSense.Core.Entities;
using CineSense.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services;

// Kişi 3 - İzleme listesi servisi
public class WatchlistService : IWatchlistService
{
    private readonly CineSenseDbContext _db;

    public WatchlistService(CineSenseDbContext db)
    {
        _db = db;
    }

    public async Task<bool> EkleAsync(int userId, int movieId)
    {
        bool filmVar = await _db.Movies.AnyAsync(m => m.Id == movieId);
        if (!filmVar) return false;

        // Zaten listedeyse tekrar eklemiyoruz
        bool listede = await ListedeMiAsync(userId, movieId);
        if (listede) return true;

        _db.WatchlistItems.Add(new WatchlistItem
        {
            UserId = userId,
            MovieId = movieId,
            EklenmeTarihi = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Aynı anda iki istek gelirse benzersiz indeks ikinciyi engeller;
            // kayıt zaten listede olduğu için başarılı sayıyoruz
            _db.ChangeTracker.Clear();
            return await ListedeMiAsync(userId, movieId);
        }

        return true;
    }

    public async Task<bool> CikarAsync(int userId, int movieId)
    {
        var kayit = await _db.WatchlistItems
            .FirstOrDefaultAsync(w => w.UserId == userId && w.MovieId == movieId);

        if (kayit == null) return false;

        _db.WatchlistItems.Remove(kayit);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IzlendiIsaretleAsync(int userId, int movieId, bool izlendi)
    {
        var kayit = await _db.WatchlistItems
            .FirstOrDefaultAsync(w => w.UserId == userId && w.MovieId == movieId);

        if (kayit == null) return false;

        kayit.Izlendi = izlendi;
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<List<WatchlistItem>> ListeleAsync(int userId)
    {
        return _db.WatchlistItems
            .Include(w => w.Movie)
                .ThenInclude(m => m!.Genres)
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderBy(w => w.Izlendi)
            .ThenByDescending(w => w.EklenmeTarihi)
            .ToListAsync();
    }

    public Task<bool> ListedeMiAsync(int userId, int movieId)
    {
        return _db.WatchlistItems
            .AnyAsync(w => w.UserId == userId && w.MovieId == movieId);
    }
}
