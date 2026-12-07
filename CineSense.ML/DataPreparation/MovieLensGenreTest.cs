
using System;

namespace CineSense.ML.DataPreparation
{
    public class MovieLensGenreTest
    {
        public void Test()
        {
            var helper = new MovieLensGenreHelper();

            string genres = "Adventure|Animation|Children|Comedy|Fantasy";

            var genreList = helper.SplitGenres(genres);

            Console.WriteLine("Filmin türleri:");

            foreach (var genre in genreList)
            {
                Console.WriteLine(genre);
            }

            Console.WriteLine("Toplam tür sayısı: " + genreList.Count);
        }
    }
}
