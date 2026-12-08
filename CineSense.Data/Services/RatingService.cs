using CineSense.Core.Entities;
using CineSense.Data;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services
{
    public class RatingService
    {
        private readonly CineSenseDbContext _context;

        public RatingService(CineSenseDbContext context)
        {
            _context = context;
        }

        // Kullanıcının filme puan vermesi veya puanını güncellemesi
        public async Task<bool> AddOrUpdateRatingAsync(
            int userId,
            int movieId,
            int score)
        {
            // Puan 1-5 arasında olmalı
            if (score < 1 || score > 5)
            {
                throw new ArgumentException(
                    "Puan 1 ile 5 arasında olmalıdır.");
            }

            // Film veritabanında var mı?
            bool movieExists = await _context.Movies
                .AnyAsync(movie => movie.Id == movieId);

            if (!movieExists)
            {
                return false;
            }

            // Kullanıcının bu filme daha önce puan verip vermediğini kontrol et
            var existingRating = await _context.Ratings
                .FirstOrDefaultAsync(rating =>
                    rating.UserId == userId &&
                    rating.MovieId == movieId);

            if (existingRating == null)
            {
                // İlk defa puan veriyorsa yeni kayıt oluştur
                var newRating = new Rating
                {
                    UserId = userId,
                    MovieId = movieId,
                    Score = score,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Ratings.Add(newRating);
            }
            else
            {
                // Daha önce puan verdiyse mevcut puanı güncelle
                existingRating.Score = score;
                existingRating.CreatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return true;
        }

        // Filmin ortalama puanını hesapla
        public async Task<double> GetAverageRatingAsync(int movieId)
        {
            var ratings = _context.Ratings
                .Where(rating => rating.MovieId == movieId);

            if (!await ratings.AnyAsync())
            {
                return 0;
            }

            return await ratings.AverageAsync(
                rating => (double)rating.Score);
        }

        // Filmin kaç kişi tarafından puanlandığını bul
        public async Task<int> GetRatingCountAsync(int movieId)
        {
            return await _context.Ratings
                .CountAsync(rating => rating.MovieId == movieId);
        }
    }
}