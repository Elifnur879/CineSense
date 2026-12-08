
using System.ComponentModel.DataAnnotations;

namespace CineSense.Core.Entities
{
    public class Rating
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int MovieId { get; set; }

        [Range(1, 5)]
        public int Score { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public Movie Movie { get; set; } = null!;
    }
}
