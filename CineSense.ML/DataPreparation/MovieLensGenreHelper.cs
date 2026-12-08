
using System;
using System.Collections.Generic;
using System.Linq;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensGenreHelper
    {
        public List<string> SplitGenres(string genres)
        {
            if (string.IsNullOrWhiteSpace(genres))
            {
                return new List<string>();
            }

            return genres
                .Split('|')
                .Where(genre => genre != "(no genres listed)")
                .Distinct()
                .ToList();
        }
    }
}
