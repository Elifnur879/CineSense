using System.ComponentModel.DataAnnotations;

namespace CineSense.Core.Entities;

// Kişi 3 - Bir kullanıcıya üretilen öneri kaydı.
// Öneri sayfası her açıldığında kullanıcının kayıtları güncellenir.
public class Recommendation
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int MovieId { get; set; }
    public Movie? Movie { get; set; }

    // Puan + duygu ile hesaplanan nihai öneri skoru (1-5)
    public float Skor { get; set; }

    // Sadece Matrix Factorization modelinin tahmini (1-5)
    public float TahminiPuan { get; set; }

    // Kullanıcıya gösterilen öneri açıklaması
    [MaxLength(300)]
    public string Neden { get; set; } = "";

    // Listede kaçıncı sırada önerildiği (1'den başlar)
    public int Sira { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}
