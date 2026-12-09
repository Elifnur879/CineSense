namespace CineSense.ML.Oneri;

/// <summary>
/// Puan ile yorum duygusunu birleştiren hibrit skor hesapları.
/// Duygu skoru, Kişi 1'in duygu analizi modelinden gelen 0-1 arası
/// "yorumun olumlu olma olasılığı"dır.
/// </summary>
public static class HibritSkorHesaplayici
{
    // Kullanıcı hem puan verip hem yorum yazdıysa duygunun etkisi
    public const float VarsayilanYorumAgirligi = 0.3f;

    // Önerilerde yapımın genel yorum duygusunun en fazla etkisi
    public const float VarsayilanDuyguAgirligi = 0.25f;

    // Güven hesabı: yorum sayısı bu değere ulaştığında güven %50 olur
    public const int GuvenYarilanmaSayisi = 5;

    /// <summary>
    /// 0-1 arası duygu skorunu 1-5 arası tahmini puana çevirir.
    /// 0 → 1 yıldız, 0.5 → 3 yıldız, 1 → 5 yıldız.
    /// Sadece yorum yazıp puan vermeyen kullanıcılar için kullanılır.
    /// </summary>
    public static float DuygudanPuan(float duyguSkoru)
    {
        float skor = Math.Clamp(duyguSkoru, 0f, 1f);
        return MatrisAyristirmaModeli.EnDusukPuan
               + skor * (MatrisAyristirmaModeli.EnYuksekPuan - MatrisAyristirmaModeli.EnDusukPuan);
    }

    /// <summary>
    /// Bir kullanıcının bir yapım hakkındaki "etkin puanı":
    /// - Sadece puan varsa: puanın kendisi
    /// - Sadece yorum varsa: duygudan üretilen tahmini puan
    /// - İkisi de varsa: puan ile duygu puanının ağırlıklı ortalaması
    /// - Hiçbiri yoksa: null
    /// </summary>
    public static float? EtkinPuan(float? puan, float? duyguSkoru,
        float yorumAgirligi = VarsayilanYorumAgirligi)
    {
        if (puan is null && duyguSkoru is null) return null;
        if (duyguSkoru is null) return MatrisAyristirmaModeli.Sinirla(puan!.Value);

        float duyguPuani = DuygudanPuan(duyguSkoru.Value);
        if (puan is null) return duyguPuani;

        float w = Math.Clamp(yorumAgirligi, 0f, 1f);
        return MatrisAyristirmaModeli.Sinirla((1 - w) * puan.Value + w * duyguPuani);
    }

    /// <summary>
    /// Yorum sayısına göre güven katsayısı (0-1). Az yorum → düşük güven.
    /// </summary>
    public static float Guven(int yorumSayisi)
    {
        if (yorumSayisi <= 0) return 0f;
        return (float)yorumSayisi / (yorumSayisi + GuvenYarilanmaSayisi);
    }

    /// <summary>
    /// Model tahminini, yapıma yazılmış tüm yorumların ortalama duygusuyla ağırlıklandırır.
    /// Yorumu olmayan yapımda tahmin değişmez. Sonuç 1-5 aralığındadır.
    /// </summary>
    public static float HibritSkor(float modelTahmini, float? ortalamaDuyguSkoru, int yorumSayisi,
        float duyguAgirligi = VarsayilanDuyguAgirligi)
    {
        if (ortalamaDuyguSkoru is null || yorumSayisi <= 0)
            return MatrisAyristirmaModeli.Sinirla(modelTahmini);

        float agirlik = Math.Clamp(duyguAgirligi, 0f, 1f) * Guven(yorumSayisi);
        float duyguPuani = DuygudanPuan(ortalamaDuyguSkoru.Value);

        return MatrisAyristirmaModeli.Sinirla((1 - agirlik) * modelTahmini + agirlik * duyguPuani);
    }
}
