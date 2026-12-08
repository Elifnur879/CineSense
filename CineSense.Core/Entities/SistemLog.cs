namespace CineSense.Core.Entities;

public class SistemLog
{
    public int Id { get; set; }
    public string Seviye { get; set; } = "Bilgi"; // "Bilgi", "Uyari", "Hata"
    public string Islem { get; set; } = "";
    public string Mesaj { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}