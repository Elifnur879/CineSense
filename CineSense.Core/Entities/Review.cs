namespace CineSense.Core.Entities;

public class Review
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    // Üye 2'nin Movie tablosu gelince Movie2ye bağlanacak.
    public int MovieId { get; set; }

    public string Metin { get; set; } = "";
    public string DuyguEtiketi { get; set; } = "";
    public float DuyguSkoru { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}
