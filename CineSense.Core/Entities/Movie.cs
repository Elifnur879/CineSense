

using System.ComponentModel.DataAnnotations;

namespace CineSense.Core.Entities
{
    public class Movie
    {
        public int Id { get; set; }
        // MovieLens veri setindeki orijinal film ID'si
        public int? MovieLensId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int? ReleaseYear { get; set; }

        public string Type { get; set; } = "Film";

        public string? PosterUrl { get; set; }

        public int? Duration { get; set; }

        public ICollection<Genre> Genres { get; set; }
            = new List<Genre>();

        public ICollection<Rating> Ratings { get; set; }
            = new List<Rating>();
    }
}
