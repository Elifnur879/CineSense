using CineSense.Core.Entities;
using CineSense.Core.Services;
using CineSense.ML.DataPreparation;
using CineSense.ML.Oneri;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data.Services;

/// <summary>
/// Kişi 3 - Hibrit öneri servisi.
/// 1) Puanlar + yorum duyguları + MovieLens puanlarıyla Matrix Factorization modeli eğitilir.
/// 2) Kullanıcının güncel puan/yorumlarından vektörü anında hesaplanır (yeniden eğitime gerek yok).
/// 3) Model tahmini, yapımın yorumlarındaki genel duyguyla ağırlıklandırılır.
/// 4) Hiç verisi olmayan kullanıcıya popüler ve beğenilen yapımlar önerilir (soğuk başlangıç).
/// </summary>
public class RecommendationService : IRecommendationService
{
    private readonly CineSenseDbContext _db;
    private readonly OneriModelDeposu _depo;
    private readonly OneriAyarlari _ayarlar;

    public RecommendationService(
        CineSenseDbContext db,
        OneriModelDeposu depo,
        OneriAyarlari ayarlar)
    {
        _db = db;
        _depo = depo;
        _ayarlar = ayarlar;
    }

    // ---------------------------------------------------------------
    // ÖNERİ ÜRETME
    // ---------------------------------------------------------------
    public async Task<OneriSonucDto> OnerileriGetirAsync(int userId, int adet = 12)
    {
        adet = Math.Clamp(adet, 1, 50);

        var model = await ModeliHazirlaAsync()
                    // Hiç veri yoksa boş model: sadece yorum duygusuna göre sıralar
                    ?? new MatrisAyristirmaModeli { GenelOrtalama = 3f, FaktorSayisi = 0 };

        // Kullanıcının puanları ve yorumları
        var puanlar = await _db.Ratings
            .Where(r => r.UserId == userId)
            .Select(r => new { r.MovieId, r.Score })
            .ToListAsync();

        var yorumlar = await _db.Reviews
            .Where(r => r.UserId == userId)
            .Select(r => new { r.MovieId, r.DuyguSkoru })
            .ToListAsync();

        var kullaniciPuanlari = EtkinPuanlariBirlestir(
            puanlar.Select(p => (userId, p.MovieId, (float)p.Score)),
            yorumlar.Select(y => (userId, y.MovieId, y.DuyguSkoru)))
            .ToDictionary(k => k.Key.MovieId, k => k.Value);

        // Her yapımın yorum duygu özeti
        var duyguOzetleri = await YapimDuyguOzetleriAsync();

        var adaylar = await _db.Movies.Select(m => m.Id).ToListAsync();

        // İzleme listesindekiler zaten kullanıcının listesinde, tekrar önermiyoruz
        var izlemeListesi = (await _db.WatchlistItems
            .Where(w => w.UserId == userId)
            .Select(w => w.MovieId)
            .ToListAsync()).ToHashSet();

        var motor = new OneriMotoru(model, _ayarlar.DuyguAgirligi);
        var sonuclar = motor.OneriUret(
            kullaniciPuanlari,
            adaylar,
            duyguOzetleri.ToDictionary(d => d.Key, d => new YapimDuyguOzeti(d.Value.Ortalama, d.Value.Adet)),
            adet,
            izlemeListesi);

        // Önerilen ve "benzer" gösterilen yapımların bilgilerini tek sorguda getir
        var gerekliIdler = sonuclar.Select(s => s.YapimId)
            .Concat(sonuclar.Where(s => s.BenzerYapimId.HasValue).Select(s => s.BenzerYapimId!.Value))
            .Distinct()
            .ToList();

        var filmler = await _db.Movies
            .Include(m => m.Genres)
            .AsNoTracking()
            .Where(m => gerekliIdler.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        var dtolar = new List<OneriDto>();
        foreach (var s in sonuclar)
        {
            if (!filmler.TryGetValue(s.YapimId, out var film)) continue;

            duyguOzetleri.TryGetValue(s.YapimId, out var ozet);

            dtolar.Add(new OneriDto
            {
                MovieId = film.Id,
                Baslik = film.Title,
                Tur = film.Type,
                CikisYili = film.ReleaseYear,
                PosterUrl = film.PosterUrl,
                Kategoriler = film.Genres.Select(g => g.Name).OrderBy(g => g).ToList(),
                Skor = MathF.Round(s.HibritSkor, 2),
                TahminiPuan = MathF.Round(s.ModelTahmini, 2),
                Neden = NedenMetni(s, filmler),
                YorumSayisi = ozet?.Adet ?? 0,
                OlumluYuzdesi = ozet == null || ozet.Adet == 0
                    ? null
                    : Math.Round((double)ozet.Olumlu / ozet.Adet * 100, 1)
            });
        }

        await OnerileriKaydetAsync(userId, dtolar);

        return new OneriSonucDto
        {
            Oneriler = dtolar,
            SogukBaslangic = sonuclar.Count > 0 && sonuclar.All(s => s.Neden == OneriNedeni.Populer),
            KullaniciPuanSayisi = puanlar.Count,
            KullaniciYorumSayisi = yorumlar.Count
        };
    }

    // ---------------------------------------------------------------
    // MODEL EĞİTİMİ
    // ---------------------------------------------------------------
    public async Task<ModelSurumu> ModeliEgitAsync()
    {
        await _depo.EgitimKilidi.WaitAsync();
        try
        {
            return await EgitVeKaydetAsync();
        }
        finally
        {
            _depo.EgitimKilidi.Release();
        }
    }

    // Model bellekte/diskte yoksa bir kez eğitir. Veri yoksa null döner.
    private async Task<MatrisAyristirmaModeli?> ModeliHazirlaAsync()
    {
        var model = _depo.Model;
        if (model != null) return model;

        await _depo.EgitimKilidi.WaitAsync();
        try
        {
            // Beklerken başka bir istek eğitmiş olabilir
            model = _depo.Model;
            if (model != null) return model;

            try
            {
                await EgitVeKaydetAsync();
            }
            catch (OneriVerisiYetersizException)
            {
                // Henüz hiç puan/yorum yok
                return null;
            }

            return _depo.Model;
        }
        finally
        {
            _depo.EgitimKilidi.Release();
        }
    }

    private async Task<ModelSurumu> EgitVeKaydetAsync()
    {
        var veri = await EgitimVerisiHazirlaAsync();

        if (veri.Count < 2)
            throw new OneriVerisiYetersizException();

        var ayarlar = _ayarlar.Model;

        // Ağır hesaplamayı istek iş parçacığını bloklamadan yap
        var (sonModel, rmse, mae) = await Task.Run(() =>
        {
            // Başarı ölçümü: verinin %80'i ile eğit, %20'si üzerinde RMSE/MAE hesapla
            var (egitim, test) = MatrisAyristirmaModeli.EgitimTestAyir(veri, 0.2, ayarlar.RastgeleTohum);
            if (egitim.Count == 0 || test.Count == 0)
            {
                egitim = veri.ToList();
                test = veri.ToList();
            }

            var olcumModeli = MatrisAyristirmaModeli.Egit(egitim, ayarlar);
            var (r, m) = olcumModeli.Degerlendir(test);

            // Kullanılacak son model tüm veriyle eğitilir
            var tamModel = MatrisAyristirmaModeli.Egit(veri, ayarlar);
            return (tamModel, r, m);
        });

        _depo.Guncelle(sonModel);

        var surum = new ModelSurumu
        {
            ModelTipi = "OneriSistemi",
            Surum = $"v{DateTime.UtcNow:yyyyMMdd.HHmm}",
            Rmse = Math.Round(rmse, 4),
            Mae = Math.Round(mae, 4),
            VeriSayisi = veri.Count,
            EgitimTarihi = DateTime.UtcNow
        };

        _db.ModelSurumleri.Add(surum);
        _db.SistemLoglari.Add(new SistemLog
        {
            Seviye = "Bilgi",
            Islem = "OneriModeliEgitimi",
            Mesaj = $"Öneri modeli eğitildi ({surum.Surum}). " +
                    $"Veri: {surum.VeriSayisi}, RMSE: {surum.Rmse}, MAE: {surum.Mae}"
        });
        await _db.SaveChangesAsync();

        return surum;
    }

    // Uygulama puanları + yorum duyguları + MovieLens puanları
    private async Task<List<PuanKaydi>> EgitimVerisiHazirlaAsync()
    {
        var puanlar = await _db.Ratings
            .Select(r => new { r.UserId, r.MovieId, r.Score })
            .ToListAsync();

        var yorumlar = await _db.Reviews
            .Select(r => new { r.UserId, r.MovieId, r.DuyguSkoru })
            .ToListAsync();

        var veri = EtkinPuanlariBirlestir(
                puanlar.Select(p => (p.UserId, p.MovieId, (float)p.Score)),
                yorumlar.Select(y => (y.UserId, y.MovieId, y.DuyguSkoru)))
            .Select(k => new PuanKaydi(k.Key.UserId, k.Key.MovieId, k.Value))
            .ToList();

        veri.AddRange(await MovieLensPuanlariAsync());
        return veri;
    }

    // Kişi 2'nin MovieLens okuma/temizleme sınıflarıyla puanları okur ve
    // MovieLens film Id'lerini veritabanındaki Movie.Id'lere çevirir.
    private async Task<List<PuanKaydi>> MovieLensPuanlariAsync()
    {
        var yol = _ayarlar.MovieLensPuanYolu;
        if (string.IsNullOrWhiteSpace(yol) || !File.Exists(yol))
            return new List<PuanKaydi>();

        var eslesme = (await _db.Movies
                .Where(m => m.MovieLensId != null)
                .Select(m => new { m.Id, MovieLensId = m.MovieLensId!.Value })
                .ToListAsync())
            .GroupBy(m => m.MovieLensId)
            .ToDictionary(g => g.Key, g => g.First().Id);

        if (eslesme.Count == 0)
            return new List<PuanKaydi>();

        try
        {
            var okuyucu = new MovieLensDataReader();
            var temiz = okuyucu.CleanRatings(okuyucu.ReadRatings(yol));

            // MovieLens kullanıcılarına negatif anahtar veriyoruz ki
            // uygulamadaki kullanıcı Id'leriyle karışmasın
            return temiz
                .Where(r => eslesme.ContainsKey(r.MovieId))
                .Select(r => new PuanKaydi(-r.UserId, eslesme[r.MovieId], r.Rating))
                .ToList();
        }
        catch (Exception ex)
        {
            _db.SistemLoglari.Add(new SistemLog
            {
                Seviye = "Uyari",
                Islem = "OneriModeliEgitimi",
                Mesaj = "MovieLens puanları okunamadı, sadece uygulama verisi kullanıldı: " + ex.Message
            });
            return new List<PuanKaydi>();
        }
    }

    // ---------------------------------------------------------------
    // YARDIMCI METOTLAR
    // ---------------------------------------------------------------

    // Aynı kullanıcı-yapım çifti için puan ve yorum duygusunu tek "etkin puan"da birleştirir.
    // Puan vermeyip sadece yorum yazan kullanıcıda puan, duygudan tahmin edilir.
    private Dictionary<(int UserId, int MovieId), float> EtkinPuanlariBirlestir(
        IEnumerable<(int UserId, int MovieId, float Puan)> puanlar,
        IEnumerable<(int UserId, int MovieId, float DuyguSkoru)> yorumlar)
    {
        var puanSozlugu = new Dictionary<(int, int), float>();
        foreach (var p in puanlar)
            puanSozlugu[(p.UserId, p.MovieId)] = p.Puan;

        // Aynı yapıma birden fazla yorum yazıldıysa duygu skorlarının ortalaması alınır
        var duyguSozlugu = yorumlar
            .GroupBy(y => (y.UserId, y.MovieId))
            .ToDictionary(g => g.Key, g => g.Average(y => y.DuyguSkoru));

        var sonuc = new Dictionary<(int UserId, int MovieId), float>();
        foreach (var anahtar in puanSozlugu.Keys.Union(duyguSozlugu.Keys))
        {
            float? puan = puanSozlugu.TryGetValue(anahtar, out var p) ? p : null;
            float? duygu = duyguSozlugu.TryGetValue(anahtar, out var d) ? d : null;

            var etkin = HibritSkorHesaplayici.EtkinPuan(puan, duygu, _ayarlar.YorumAgirligi);
            if (etkin.HasValue) sonuc[anahtar] = etkin.Value;
        }

        return sonuc;
    }

    private sealed record DuyguIstatistigi(float Ortalama, int Adet, int Olumlu);

    private async Task<Dictionary<int, DuyguIstatistigi>> YapimDuyguOzetleriAsync()
    {
        var yorumlar = await _db.Reviews
            .Select(r => new { r.MovieId, r.DuyguSkoru, r.DuyguEtiketi })
            .ToListAsync();

        return yorumlar
            .GroupBy(r => r.MovieId)
            .ToDictionary(
                g => g.Key,
                g => new DuyguIstatistigi(
                    g.Average(r => r.DuyguSkoru),
                    g.Count(),
                    g.Count(r => r.DuyguEtiketi == "Olumlu" || r.DuyguEtiketi == "Pozitif")));
    }

    private static string NedenMetni(OneriSonucu sonuc, IReadOnlyDictionary<int, Movie> filmler)
    {
        switch (sonuc.Neden)
        {
            case OneriNedeni.BenzerYapim
                when sonuc.BenzerYapimId is int benzerId && filmler.TryGetValue(benzerId, out var benzer):
                return $"\"{benzer.Title}\" yapımını beğendiğin için";
            case OneriNedeni.Populer:
                return "İzleyicilerin en beğendiği yapımlardan";
            default:
                return "Puanlarına ve yorumlarına göre zevkine uygun";
        }
    }

    private async Task OnerileriKaydetAsync(int userId, List<OneriDto> oneriler)
    {
        // Oturumdaki kullanıcı veritabanında yoksa (ör. silinmişse) kaydetmiyoruz
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return;

        await _db.Recommendations
            .Where(r => r.UserId == userId)
            .ExecuteDeleteAsync();

        // Silinen eski kayıtlar bu istekte takip ediliyorsa takipten çıkar
        foreach (var eski in _db.ChangeTracker.Entries<Recommendation>()
                     .Where(e => e.Entity.UserId == userId)
                     .ToList())
        {
            eski.State = EntityState.Detached;
        }

        int sira = 1;
        foreach (var o in oneriler)
        {
            _db.Recommendations.Add(new Recommendation
            {
                UserId = userId,
                MovieId = o.MovieId,
                Skor = o.Skor,
                TahminiPuan = o.TahminiPuan,
                Neden = o.Neden.Length > 300 ? o.Neden[..300] : o.Neden,
                Sira = sira++,
                OlusturmaTarihi = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
    }
}

// Kişi 3 - Eğitim için hiç (veya yeterli) puan/yorum yoksa fırlatılır
public class OneriVerisiYetersizException : InvalidOperationException
{
    public OneriVerisiYetersizException()
        : base("Öneri modelini eğitmek için yeterli puan veya yorum verisi yok.")
    {
    }
}
