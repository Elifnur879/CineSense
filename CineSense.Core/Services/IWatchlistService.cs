using CineSense.Core.Entities;

namespace CineSense.Core.Services;

// Kişi 3 - İzleme listesi işlemleri
public interface IWatchlistService
{
    // Yapımı listeye ekler. Yapım yoksa false, zaten listedeyse true döner.
    Task<bool> EkleAsync(int userId, int movieId);

    // Yapımı listeden çıkarır. Listede değilse false döner.
    Task<bool> CikarAsync(int userId, int movieId);

    // İzlendi / izlenmedi işaretler. Listede değilse false döner.
    Task<bool> IzlendiIsaretleAsync(int userId, int movieId, bool izlendi);

    // Kullanıcının listesi (yapım bilgisiyle birlikte, en yeni en üstte)
    Task<List<WatchlistItem>> ListeleAsync(int userId);

    Task<bool> ListedeMiAsync(int userId, int movieId);
}
