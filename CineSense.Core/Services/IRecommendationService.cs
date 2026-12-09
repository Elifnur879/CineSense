using CineSense.Core.Entities;

namespace CineSense.Core.Services;

// Kişi 3 - "Sana önerilenler" listesindeki tek bir öneri
public class OneriDto
{
    public int MovieId { get; set; }
    public string Baslik { get; set; } = "";
    public string Tur { get; set; } = "Film";
    public int? CikisYili { get; set; }
    public string? PosterUrl { get; set; }
    public List<string> Kategoriler { get; set; } = new();

    // 1-5 arası hibrit skor (model tahmini + yorum duygusu)
    public float Skor { get; set; }
    public float TahminiPuan { get; set; }

    // Kullanıcıya gösterilecek açıklama, ör. "Toy Story'i beğendiğin için"
    public string Neden { get; set; } = "";

    // Yapıma yazılan yorumların olumlu oranı (yorum yoksa null)
    public double? OlumluYuzdesi { get; set; }
    public int YorumSayisi { get; set; }
}

public class OneriSonucDto
{
    public List<OneriDto> Oneriler { get; set; } = new();

    // Kullanıcı hakkında hiç veri yoksa popüler yapımlar önerilir
    public bool SogukBaslangic { get; set; }

    // Öneriyi oluştururken kullanılan puan / yorum sayısı
    public int KullaniciPuanSayisi { get; set; }
    public int KullaniciYorumSayisi { get; set; }
}

public interface IRecommendationService
{
    // Kullanıcıya öneri üretir, Recommendations tablosuna kaydeder ve döner
    Task<OneriSonucDto> OnerileriGetirAsync(int userId, int adet = 12);

    // Öneri modelini (Matrix Factorization) yeniden eğitir, RMSE/MAE ölçer,
    // ModelSurumleri tablosuna "OneriSistemi" kaydı ekler
    Task<ModelSurumu> ModeliEgitAsync();
}
