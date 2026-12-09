using System.ComponentModel.DataAnnotations;
using CineSense.Core.Entities;

namespace CineSense.Web.Models;

public class YorumEkleViewModel
{
    public int MovieId { get; set; }

    [Required(ErrorMessage = "Yorum boş olamaz")]
    [StringLength(2000, ErrorMessage = "Yorum en fazla 2000 karakter olabilir")]
    public string Metin { get; set; } = "";
}

public class FilmYorumlariViewModel
{
    public int MovieId { get; set; }
    public string FilmAdi { get; set; } = "";
    public List<Review> Yorumlar { get; set; } = new();
}
