using CineSense.Core.Entities;

namespace CineSense.Core.Services;

public class AdminOzetDto
{
    public int ToplamKullanici { get; set; }
    public int ToplamFilm { get; set; }
    public int ToplamYorum { get; set; }
    public int ToplamPuan { get; set; }
    public int OlumluYorumSayisi { get; set; }
    public int OlumsuzYorumSayisi { get; set; }
    public double GenelOlumluOrani { get; set; }
    public List<FilmDuyguOzetiDto> FilmOzetleri { get; set; } = new();
    public List<ModelSurumu> ModelGecmisi { get; set; } = new();
    public List<SistemLog> SonLoglar { get; set; } = new();
}

public class FilmDuyguOzetiDto
{
    public int MovieId { get; set; }
    public string FilmAdi { get; set; } = "";
    public int ToplamYorum { get; set; }
    public int OlumluSayisi { get; set; }
    public int OlumsuzSayisi { get; set; }
    public double OlumluYuzdesi { get; set; }
    public double OrtalamaPuan { get; set; }
}

public interface IAdminService
{
    Task<AdminOzetDto> OzetGetirAsync();
    Task<FilmDuyguOzetiDto?> FilmDuyguOzetiGetirAsync(int movieId);
    Task LogEkleAsync(string seviye, string islem, string mesaj);
    Task ModelSurumuKaydetAsync(ModelSurumu surum);
}