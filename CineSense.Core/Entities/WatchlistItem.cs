namespace CineSense.Core.Entities;

// Kişi 3 - İzleme listesi kaydı. Bir yapım listeye bir kez eklenebilir.
public class WatchlistItem
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int MovieId { get; set; }
    public Movie? Movie { get; set; }

    public bool Izlendi { get; set; }

    public DateTime EklenmeTarihi { get; set; } = DateTime.UtcNow;
}
