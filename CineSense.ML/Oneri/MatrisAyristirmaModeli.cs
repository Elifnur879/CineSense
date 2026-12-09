using System.Text.Json;
using System.Text.Json.Serialization;

namespace CineSense.ML.Oneri;

// Eğitimde kullanılan tek bir (kullanıcı, yapım, puan) kaydı.
// KullaniciAnahtari: uygulama kullanıcıları için pozitif Id,
// MovieLens kullanıcıları için negatif sayı kullanılır (çakışmasın diye).
// YapimAnahtari: veritabanındaki Movie.Id değeridir.
public record PuanKaydi(int KullaniciAnahtari, int YapimAnahtari, float Puan);

// Model eğitimi için ayarlanabilir değerler
public class MatrisAyristirmaAyarlari
{
    public int FaktorSayisi { get; set; } = 20;
    public int IterasyonSayisi { get; set; } = 30;
    public float OgrenmeOrani { get; set; } = 0.01f;
    public float Duzenlilestirme { get; set; } = 0.05f;
    public int RastgeleTohum { get; set; } = 42;
}

// Bir yapımın eğitim verisindeki puan istatistikleri (popülerlik için)
public class YapimIstatistigi
{
    public int PuanSayisi { get; set; }
    public float OrtalamaPuan { get; set; }
}

// Yeni puanlarla anında hesaplanan kullanıcı vektörü (fold-in)
public class KullaniciVektoru
{
    public float Sapma { get; set; }
    public float[] Faktorler { get; set; } = Array.Empty<float>();
}

/// <summary>
/// Sapma terimli (biased) Matrix Factorization modeli.
/// Tahmin = genel ortalama + kullanıcı sapması + yapım sapması + (kullanıcı vektörü · yapım vektörü)
/// Stokastik gradyan inişi (SGD) ile eğitilir. Dış paket gerektirmez,
/// bu yüzden Windows, macOS (M1/M2 dahil) ve Linux'ta aynı şekilde çalışır.
/// </summary>
public class MatrisAyristirmaModeli
{
    public const float EnDusukPuan = 1f;
    public const float EnYuksekPuan = 5f;

    public int FaktorSayisi { get; set; }
    public float GenelOrtalama { get; set; }
    public float Duzenlilestirme { get; set; }

    public Dictionary<int, float> KullaniciSapmalari { get; set; } = new();
    public Dictionary<int, float[]> KullaniciFaktorleri { get; set; } = new();
    public Dictionary<int, float> YapimSapmalari { get; set; } = new();
    public Dictionary<int, float[]> YapimFaktorleri { get; set; } = new();
    public Dictionary<int, YapimIstatistigi> YapimIstatistikleri { get; set; } = new();

    public int EgitimVeriSayisi { get; set; }

    public bool YapimiBiliyor(int yapim) => YapimFaktorleri.ContainsKey(yapim);
    public bool KullaniciyiBiliyor(int kullanici) => KullaniciFaktorleri.ContainsKey(kullanici);
    [JsonIgnore]
    public IEnumerable<int> BilinenYapimlar => YapimFaktorleri.Keys;

    // ---------------------------------------------------------------
    // EĞİTİM
    // ---------------------------------------------------------------
    public static MatrisAyristirmaModeli Egit(
        IReadOnlyList<PuanKaydi> veri,
        MatrisAyristirmaAyarlari? ayarlar = null)
    {
        ayarlar ??= new MatrisAyristirmaAyarlari();

        if (veri.Count == 0)
            throw new ArgumentException("Eğitim için en az bir puan kaydı gerekli.", nameof(veri));

        var rastgele = new Random(ayarlar.RastgeleTohum);
        int k = ayarlar.FaktorSayisi;

        var model = new MatrisAyristirmaModeli
        {
            FaktorSayisi = k,
            Duzenlilestirme = ayarlar.Duzenlilestirme,
            GenelOrtalama = (float)veri.Average(p => p.Puan),
            EgitimVeriSayisi = veri.Count
        };

        // Kullanıcı ve yapım vektörlerini küçük rastgele değerlerle başlat.
        // Sıralı dolaşma, aynı tohumla hep aynı modelin çıkmasını sağlar.
        foreach (var kullanici in veri.Select(p => p.KullaniciAnahtari).Distinct().OrderBy(x => x))
        {
            model.KullaniciSapmalari[kullanici] = 0f;
            model.KullaniciFaktorleri[kullanici] = RastgeleVektor(rastgele, k);
        }

        foreach (var yapim in veri.Select(p => p.YapimAnahtari).Distinct().OrderBy(x => x))
        {
            model.YapimSapmalari[yapim] = 0f;
            model.YapimFaktorleri[yapim] = RastgeleVektor(rastgele, k);
        }

        // Popülerlik istatistikleri (soğuk başlangıç için)
        foreach (var grup in veri.GroupBy(p => p.YapimAnahtari))
        {
            model.YapimIstatistikleri[grup.Key] = new YapimIstatistigi
            {
                PuanSayisi = grup.Count(),
                OrtalamaPuan = (float)grup.Average(p => p.Puan)
            };
        }

        var sira = Enumerable.Range(0, veri.Count).ToArray();
        float lr = ayarlar.OgrenmeOrani;
        float reg = ayarlar.Duzenlilestirme;

        for (int iterasyon = 0; iterasyon < ayarlar.IterasyonSayisi; iterasyon++)
        {
            Karistir(sira, rastgele);

            foreach (int indeks in sira)
            {
                var kayit = veri[indeks];
                var pu = model.KullaniciFaktorleri[kayit.KullaniciAnahtari];
                var qi = model.YapimFaktorleri[kayit.YapimAnahtari];
                float bu = model.KullaniciSapmalari[kayit.KullaniciAnahtari];
                float bi = model.YapimSapmalari[kayit.YapimAnahtari];

                float tahmin = model.GenelOrtalama + bu + bi + Carpim(pu, qi);
                float hata = kayit.Puan - tahmin;

                model.KullaniciSapmalari[kayit.KullaniciAnahtari] = bu + lr * (hata - reg * bu);
                model.YapimSapmalari[kayit.YapimAnahtari] = bi + lr * (hata - reg * bi);

                for (int f = 0; f < k; f++)
                {
                    float puf = pu[f];
                    float qif = qi[f];
                    pu[f] += lr * (hata * qif - reg * puf);
                    qi[f] += lr * (hata * puf - reg * qif);
                }
            }
        }

        return model;
    }

    // ---------------------------------------------------------------
    // TAHMİN
    // ---------------------------------------------------------------

    // Eğitimde görülen kullanıcı için tahmin. Bilinmeyen kullanıcı/yapımda
    // elde olan sapmalarla (veya genel ortalamayla) tahmin yapılır.
    public float Tahmin(int kullanici, int yapim)
    {
        float sonuc = GenelOrtalama;

        if (KullaniciSapmalari.TryGetValue(kullanici, out var bu)) sonuc += bu;
        if (YapimSapmalari.TryGetValue(yapim, out var bi)) sonuc += bi;

        if (KullaniciFaktorleri.TryGetValue(kullanici, out var pu) &&
            YapimFaktorleri.TryGetValue(yapim, out var qi))
        {
            sonuc += Carpim(pu, qi);
        }

        return Sinirla(sonuc);
    }

    // Modeli yeniden eğitmeden, kullanıcının güncel puanlarından vektörünü hesaplar.
    // Böylece yeni kayıt olan ya da yeni puan veren kullanıcı anında kişisel öneri alır.
    // Ridge regresyon ile kapalı formda çözülür: (ZᵀZ + λI) x = Zᵀ y
    public KullaniciVektoru KullaniciVektoruHesapla(IReadOnlyDictionary<int, float> kullaniciPuanlari)
    {
        var kullanilabilir = kullaniciPuanlari
            .Where(p => YapimFaktorleri.ContainsKey(p.Key))
            .ToList();

        int boyut = FaktorSayisi + 1; // ilk eleman kullanıcı sapması
        if (kullanilabilir.Count == 0)
            return new KullaniciVektoru { Sapma = 0f, Faktorler = new float[FaktorSayisi] };

        var a = new double[boyut, boyut];
        var b = new double[boyut];

        foreach (var (yapim, puan) in kullanilabilir)
        {
            var q = YapimFaktorleri[yapim];
            double hedef = puan - GenelOrtalama - YapimSapmalari[yapim];

            var z = new double[boyut];
            z[0] = 1.0;
            for (int f = 0; f < FaktorSayisi; f++) z[f + 1] = q[f];

            for (int i = 0; i < boyut; i++)
            {
                b[i] += z[i] * hedef;
                for (int j = 0; j < boyut; j++)
                    a[i, j] += z[i] * z[j];
            }
        }

        // Az puanı olan kullanıcıda aşırı uyumu engellemek için düzenlileştirme
        double lambda = 1.0 + Duzenlilestirme * kullanilabilir.Count;
        for (int i = 0; i < boyut; i++) a[i, i] += lambda;

        var x = DenklemCoz(a, b);

        return new KullaniciVektoru
        {
            Sapma = (float)x[0],
            Faktorler = x.Skip(1).Select(d => (float)d).ToArray()
        };
    }

    public float Tahmin(KullaniciVektoru kullanici, int yapim)
    {
        float sonuc = GenelOrtalama + kullanici.Sapma;

        if (YapimSapmalari.TryGetValue(yapim, out var bi)) sonuc += bi;
        if (YapimFaktorleri.TryGetValue(yapim, out var qi)) sonuc += Carpim(kullanici.Faktorler, qi);

        return Sinirla(sonuc);
    }

    // Az oylanmış yapımların öne çıkmaması için Bayes ortalaması:
    // (n * ortalama + m * genel ortalama) / (n + m)
    public float PopulerlikSkoru(int yapim, int minimumOy = 10)
    {
        if (!YapimIstatistikleri.TryGetValue(yapim, out var ist))
            return GenelOrtalama;

        return (ist.PuanSayisi * ist.OrtalamaPuan + minimumOy * GenelOrtalama)
               / (ist.PuanSayisi + minimumOy);
    }

    // İki yapımın gizli vektörleri arasındaki kosinüs benzerliği (-1..1)
    public float Benzerlik(int yapim1, int yapim2)
    {
        if (!YapimFaktorleri.TryGetValue(yapim1, out var a) ||
            !YapimFaktorleri.TryGetValue(yapim2, out var b))
            return 0f;

        double carpim = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            carpim += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }

        if (na == 0 || nb == 0) return 0f;
        return (float)(carpim / (Math.Sqrt(na) * Math.Sqrt(nb)));
    }

    // ---------------------------------------------------------------
    // DEĞERLENDİRME (RMSE / MAE)
    // ---------------------------------------------------------------
    public (double Rmse, double Mae) Degerlendir(IEnumerable<PuanKaydi> testVerisi)
    {
        double kareToplam = 0, mutlakToplam = 0;
        int adet = 0;

        foreach (var kayit in testVerisi)
        {
            double hata = kayit.Puan - Tahmin(kayit.KullaniciAnahtari, kayit.YapimAnahtari);
            kareToplam += hata * hata;
            mutlakToplam += Math.Abs(hata);
            adet++;
        }

        if (adet == 0) return (0, 0);
        return (Math.Sqrt(kareToplam / adet), mutlakToplam / adet);
    }

    // Veriyi tohumlu olarak eğitim/test diye ikiye böler
    public static (List<PuanKaydi> Egitim, List<PuanKaydi> Test) EgitimTestAyir(
        IReadOnlyList<PuanKaydi> veri, double testOrani = 0.2, int tohum = 42)
    {
        var rastgele = new Random(tohum);
        var egitim = new List<PuanKaydi>();
        var test = new List<PuanKaydi>();

        foreach (var kayit in veri)
        {
            if (rastgele.NextDouble() < testOrani) test.Add(kayit);
            else egitim.Add(kayit);
        }

        return (egitim, test);
    }

    // ---------------------------------------------------------------
    // KAYDET / YÜKLE
    // ---------------------------------------------------------------
    public void Kaydet(string yol)
    {
        var klasor = Path.GetDirectoryName(yol);
        if (!string.IsNullOrEmpty(klasor))
            Directory.CreateDirectory(klasor);

        // Yarım kalmış yazma modeli bozmasın diye önce geçici dosyaya yaz
        string geciciYol = yol + ".tmp";
        using (var akis = File.Create(geciciYol))
        {
            JsonSerializer.Serialize(akis, this);
        }
        File.Move(geciciYol, yol, overwrite: true);
    }

    public static MatrisAyristirmaModeli? Yukle(string yol)
    {
        if (!File.Exists(yol)) return null;

        using var akis = File.OpenRead(yol);
        return JsonSerializer.Deserialize<MatrisAyristirmaModeli>(akis);
    }

    // ---------------------------------------------------------------
    // YARDIMCI METOTLAR
    // ---------------------------------------------------------------
    public static float Sinirla(float puan) => Math.Clamp(puan, EnDusukPuan, EnYuksekPuan);

    private static float Carpim(float[] a, float[] b)
    {
        float toplam = 0f;
        for (int i = 0; i < a.Length; i++) toplam += a[i] * b[i];
        return toplam;
    }

    private static float[] RastgeleVektor(Random rastgele, int boyut)
    {
        var v = new float[boyut];
        for (int i = 0; i < boyut; i++)
            v[i] = (float)(rastgele.NextDouble() - 0.5) * 0.1f;
        return v;
    }

    private static void Karistir(int[] dizi, Random rastgele)
    {
        for (int i = dizi.Length - 1; i > 0; i--)
        {
            int j = rastgele.Next(i + 1);
            (dizi[i], dizi[j]) = (dizi[j], dizi[i]);
        }
    }

    // Gauss eliminasyonu (kısmi pivotlama ile). Matris simetrik pozitif tanımlı olduğundan kararlıdır.
    private static double[] DenklemCoz(double[,] a, double[] b)
    {
        int n = b.Length;
        var m = (double[,])a.Clone();
        var y = (double[])b.Clone();

        for (int sutun = 0; sutun < n; sutun++)
        {
            int pivot = sutun;
            for (int satir = sutun + 1; satir < n; satir++)
                if (Math.Abs(m[satir, sutun]) > Math.Abs(m[pivot, sutun])) pivot = satir;

            if (pivot != sutun)
            {
                for (int j = 0; j < n; j++) (m[sutun, j], m[pivot, j]) = (m[pivot, j], m[sutun, j]);
                (y[sutun], y[pivot]) = (y[pivot], y[sutun]);
            }

            double bolen = m[sutun, sutun];
            if (Math.Abs(bolen) < 1e-12) continue;

            for (int satir = sutun + 1; satir < n; satir++)
            {
                double carpan = m[satir, sutun] / bolen;
                if (carpan == 0) continue;
                for (int j = sutun; j < n; j++) m[satir, j] -= carpan * m[sutun, j];
                y[satir] -= carpan * y[sutun];
            }
        }

        var x = new double[n];
        for (int i = n - 1; i >= 0; i--)
        {
            double toplam = y[i];
            for (int j = i + 1; j < n; j++) toplam -= m[i, j] * x[j];
            x[i] = Math.Abs(m[i, i]) < 1e-12 ? 0 : toplam / m[i, i];
        }

        return x;
    }
}
