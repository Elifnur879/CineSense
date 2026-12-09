namespace CineSense.ML.Oneri;

// Bir yapımın tüm yorumlarından çıkan duygu özeti
public record YapimDuyguOzeti(float OrtalamaDuyguSkoru, int YorumSayisi);

public enum OneriNedeni
{
    // Kullanıcının beğendiği bir yapıma benziyor
    BenzerYapim,
    // Kullanıcının zevkine göre model yüksek puan tahmin ediyor
    KisiselTahmin,
    // Kullanıcı hakkında veri yok: popüler ve beğenilen yapım
    Populer
}

public record OneriSonucu(
    int YapimId,
    float HibritSkor,
    float ModelTahmini,
    OneriNedeni Neden,
    int? BenzerYapimId);

/// <summary>
/// Matrix Factorization tahminini yorum duygusuyla birleştirip
/// kullanıcıya özel sıralı öneri listesi üretir.
/// Veritabanından bağımsızdır; servis katmanı veriyi hazırlayıp buraya verir.
/// </summary>
public class OneriMotoru
{
    private readonly MatrisAyristirmaModeli _model;
    private readonly float _duyguAgirligi;

    // Benzerlik nedeni göstermek için gereken en düşük kosinüs benzerliği
    private const float BenzerlikEsigi = 0.3f;

    // "Beğendiği yapım" sayılması için gereken en düşük etkin puan
    private const float BegeniEsigi = 4f;

    // Model tahminine güvenmek için gereken puan sayısı (bu kadar puanda güven %50)
    private const int GuvenSabiti = 15;

    public OneriMotoru(MatrisAyristirmaModeli model,
        float duyguAgirligi = HibritSkorHesaplayici.VarsayilanDuyguAgirligi)
    {
        _model = model;
        _duyguAgirligi = duyguAgirligi;
    }

    /// <param name="kullaniciPuanlari">Yapım Id → etkin puan (puan + yorum duygusu birleşik)</param>
    /// <param name="adaylar">Önerilebilecek yapım Id'leri</param>
    /// <param name="duyguOzetleri">Yapım Id → yorumların duygu özeti</param>
    /// <param name="haricTut">Önerilmeyecek yapımlar (ör. zaten puanladıkları)</param>
    public List<OneriSonucu> OneriUret(
        IReadOnlyDictionary<int, float> kullaniciPuanlari,
        IEnumerable<int> adaylar,
        IReadOnlyDictionary<int, YapimDuyguOzeti> duyguOzetleri,
        int adet,
        ISet<int>? haricTut = null)
    {
        if (adet <= 0) return new List<OneriSonucu>();

        bool sogukBaslangic = !kullaniciPuanlari.Keys.Any(_model.YapimiBiliyor);
        var vektor = sogukBaslangic ? null : _model.KullaniciVektoruHesapla(kullaniciPuanlari);

        var adaySkorlari = new List<(int Yapim, float Hibrit, float Tahmin)>();

        foreach (int yapim in adaylar.Distinct())
        {
            if (kullaniciPuanlari.ContainsKey(yapim)) continue;
            if (haricTut != null && haricTut.Contains(yapim)) continue;

            float tahmin;
            if (vektor != null && _model.YapimiBiliyor(yapim))
            {
                // Çok az puanı olan yapımlarda model tahmini güvenilmez;
                // tahmini puan sayısına göre popülerlik skoruna doğru çekiyoruz.
                int puanSayisi = _model.YapimIstatistikleri.TryGetValue(yapim, out var ist) ? ist.PuanSayisi : 0;
                float guven = (float)puanSayisi / (puanSayisi + GuvenSabiti);
                tahmin = guven * _model.Tahmin(vektor, yapim)
                         + (1 - guven) * _model.PopulerlikSkoru(yapim);
            }
            else
            {
                tahmin = _model.PopulerlikSkoru(yapim);
            }

            duyguOzetleri.TryGetValue(yapim, out var ozet);
            float hibrit = HibritSkorHesaplayici.HibritSkor(
                tahmin, ozet?.OrtalamaDuyguSkoru, ozet?.YorumSayisi ?? 0, _duyguAgirligi);

            adaySkorlari.Add((yapim, hibrit, tahmin));
        }

        var secilenler = adaySkorlari
            .OrderByDescending(a => a.Hibrit)
            .ThenByDescending(a => _model.YapimIstatistikleri.TryGetValue(a.Yapim, out var i) ? i.PuanSayisi : 0)
            .ThenBy(a => a.Yapim)
            .Take(adet)
            .ToList();

        // Kullanıcının beğendiği yapımlar ("X'i beğendiğin için" açıklaması için)
        var begenilenler = kullaniciPuanlari
            .Where(p => p.Value >= BegeniEsigi && _model.YapimiBiliyor(p.Key))
            .Select(p => p.Key)
            .ToList();

        return secilenler.Select(s =>
        {
            if (sogukBaslangic)
                return new OneriSonucu(s.Yapim, s.Hibrit, s.Tahmin, OneriNedeni.Populer, null);

            int? enBenzer = null;
            float enYuksek = BenzerlikEsigi;
            foreach (int begenilen in begenilenler)
            {
                float benzerlik = _model.Benzerlik(s.Yapim, begenilen);
                if (benzerlik > enYuksek)
                {
                    enYuksek = benzerlik;
                    enBenzer = begenilen;
                }
            }

            return new OneriSonucu(
                s.Yapim, s.Hibrit, s.Tahmin,
                enBenzer.HasValue ? OneriNedeni.BenzerYapim : OneriNedeni.KisiselTahmin,
                enBenzer);
        }).ToList();
    }
}
