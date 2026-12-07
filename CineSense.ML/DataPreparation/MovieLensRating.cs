using CsvHelper.Configuration.Attributes;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensRating
    {
        [Name("userId")]
        public int UserId { get; set; }

        [Name("movieId")]
        public int MovieId { get; set; }

        [Name("rating")]
        public float Rating { get; set; }

        [Name("timestamp")]
        public long Timestamp { get; set; }
    }
}