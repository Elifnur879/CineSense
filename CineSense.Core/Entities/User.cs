namespace CineSense.Core.Entities;

public class User
{
    public int Id { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string Email { get; set; } = "";
    public string SifreHash { get; set; } = "";
    public string Rol { get; set; } = "Kullanici";
    public DateTime KayitTarihi { get; set; } = DateTime.UtcNow;

    public List<Review> Yorumlar { get; set; } = new();
}
