using CineSense.Core.Entities;

namespace CineSense.Core.Services;

public interface IReviewService
{
    Task<Review> YorumEkle(int userId, int movieId, string metin);
    Task<bool> YorumSil(int reviewId, int userId);
    Task<List<Review>> FilmYorumlari(int movieId);
}
