using CineSense.Core.Services;
using CineSense.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Tests;

// Her test için bellekte geçici bir veritabanı açar, test bitince siler
public class TestVeritabani : IDisposable
{
    private readonly SqliteConnection _baglanti;
    public CineSenseDbContext Db { get; }

    public TestVeritabani()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();

        var secenekler = new DbContextOptionsBuilder<CineSenseDbContext>()
            .UseSqlite(_baglanti)
            .Options;

        Db = new CineSenseDbContext(secenekler);
        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _baglanti.Dispose();
    }
}

// Gerçek modeli yüklemek yerine hep aynı cevabı veren sahte analizci
public class SahteDuyguAnalizci : IDuyguAnalizci
{
    private readonly DuyguSonucu _sonuc;

    public SahteDuyguAnalizci(string etiket = "Olumlu", float skor = 0.9f)
    {
        _sonuc = new DuyguSonucu(etiket, skor);
    }

    public DuyguSonucu Analiz(string yorum) => _sonuc;
}
