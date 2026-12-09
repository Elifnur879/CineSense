using CineSense.ML.Oneri;

namespace CineSense.Data.Services;

// Kişi 3 - Öneri sistemi ayarları
public class OneriAyarlari
{
    // Eğitilen modelin kaydedileceği dosya
    public string ModelYolu { get; set; } =
        Path.Combine(AppContext.BaseDirectory, "Model", "oneri-model.json");

    // MovieLens puanları (Kişi 2'nin veri hattı). null ise sadece uygulama verisi kullanılır.
    public string? MovieLensPuanYolu { get; set; } =
        Path.Combine(AppContext.BaseDirectory, "Data", "MovieLens", "ratings.csv");

    public MatrisAyristirmaAyarlari Model { get; set; } = new();

    // Kullanıcı hem puan hem yorum verdiyse yorum duygusunun etkisi (0-1)
    public float YorumAgirligi { get; set; } = HibritSkorHesaplayici.VarsayilanYorumAgirligi;

    // Yapımın genel yorum duygusunun öneri skoruna en fazla etkisi (0-1)
    public float DuyguAgirligi { get; set; } = HibritSkorHesaplayici.VarsayilanDuyguAgirligi;
}

/// <summary>
/// Eğitilmiş öneri modelini bellekte tutar (uygulama boyunca tek örnek / singleton).
/// İlk ihtiyaçta diskten yükler, yeniden eğitimde hem belleği hem dosyayı günceller.
/// </summary>
public class OneriModelDeposu
{
    private readonly OneriAyarlari _ayarlar;
    private readonly object _kilit = new();
    private MatrisAyristirmaModeli? _model;
    private bool _diskKontrolEdildi;

    // Aynı anda iki eğitim çalışmasın diye
    public SemaphoreSlim EgitimKilidi { get; } = new(1, 1);

    public OneriModelDeposu(OneriAyarlari ayarlar)
    {
        _ayarlar = ayarlar;
    }

    public MatrisAyristirmaModeli? Model
    {
        get
        {
            lock (_kilit)
            {
                if (_model == null && !_diskKontrolEdildi)
                {
                    _diskKontrolEdildi = true;
                    try
                    {
                        _model = MatrisAyristirmaModeli.Yukle(_ayarlar.ModelYolu);
                    }
                    catch (Exception)
                    {
                        // Bozuk dosya varsa yok say; model yeniden eğitilir
                        _model = null;
                    }
                }

                return _model;
            }
        }
    }

    public void Guncelle(MatrisAyristirmaModeli model)
    {
        try
        {
            model.Kaydet(_ayarlar.ModelYolu);
        }
        catch (IOException)
        {
            // Dosyaya yazılamazsa model yine de bellekte kullanılır
        }
        catch (UnauthorizedAccessException)
        {
        }

        lock (_kilit)
        {
            _model = model;
            _diskKontrolEdildi = true;
        }
    }
}
