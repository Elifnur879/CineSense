# Öneri Motoru (Kişi 3)

Puanları ve yorum duygusunu birlikte kullanan hibrit film/dizi öneri sistemi.

## Neler eklendi

| Katman | Dosyalar |
|---|---|
| Veritabanı | `Core/Entities/Recommendation.cs`, `Core/Entities/WatchlistItem.cs`, `CineSenseDbContext` ilişkileri, migration `AddRecommendationAndWatchlist` |
| ML | `ML/Oneri/MatrisAyristirmaModeli.cs`, `ML/Oneri/HibritSkorHesaplayici.cs`, `ML/Oneri/OneriMotoru.cs` |
| Backend | `Data/Services/RecommendationService.cs`, `Data/Services/WatchlistService.cs`, `Data/Services/OneriModelDeposu.cs` |
| API / Controller | `Web/Controllers/OneriController.cs`, `Web/Controllers/IzlemeListesiController.cs` |
| Arayüz | `Views/Oneri/Index.cshtml`, `Views/IzlemeListesi/Index.cshtml`, film detayında izleme listesi butonu (ViewComponent), menü bağlantıları |
| Test | `MatrisAyristirmaTests`, `HibritSkorTests`, `OneriMotoruTests`, `RecommendationServiceTests`, `WatchlistServiceTests` |

## Nasıl çalışır

1. **Etkin puan:** Her kullanıcı ile yapım çifti için tek bir puan hesaplanır.
   - Yalnızca puan varsa puanın kendisi kullanılır.
   - Yalnızca yorum varsa puan, duygu skorundan tahmin edilir: `1 + 4 × duygu` (0 → 1 yıldız, 1 → 5 yıldız).
   - İkisi de varsa ağırlıklı ortalama alınır: `0.7 × puan + 0.3 × duygudan puan`.
2. **Matrix Factorization:** Uygulamadaki etkin puanlar ve MovieLens puanları (yaklaşık 100 bin) ile sapma terimli bir MF modeli SGD ile eğitilir.
   `tahmin = μ + b_kullanıcı + b_yapım + p_kullanıcı · q_yapım`
3. **Anında kişiselleştirme (fold-in):** Kullanıcının vektörü, güncel puanlarından ridge regresyonla hesaplanır. Yeni puan veren kullanıcı, model yeniden eğitilmeden kişisel öneri alır.
4. **Hibrit skor:** Model tahmini, yapımın tüm yorumlarının ortalama duygusuyla ağırlıklandırılır. Yorum sayısı arttıkça duygunun etkisi artar (en fazla %25).
5. **Soğuk başlangıç:** Hiç verisi olmayan kullanıcıya Bayes ortalamasına göre popüler ve beğenilen yapımlar önerilir. Az oy almış yapımlar bu sıralamada öne çıkmaz.
6. Öneriler `Recommendations` tablosuna sırasıyla ve açıklamasıyla ("X'i beğendiğin için") kaydedilir. İzleme listesindeki yapımlar önerilmez.

## Başarı ölçümü

Model eğitilirken verinin %80'i eğitime, %20'si teste ayrılır. RMSE ve MAE hesaplanır ve `ModelSurumleri` tablosuna `OneriSistemi` tipiyle kaydedilir, böylece yönetici panelinin model geçmişinde görünür.

MovieLens verisiyle ölçülen değerler: **RMSE ≈ 0.86**, herkese ortalamayı tahmin eden basit yöntemde **RMSE ≈ 1.04**.

## Uç noktalar

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/Oneri` | "Sana önerilenler" sayfası (giriş gerekli) |
| GET | `/api/oneriler?adet=10` | Önerileri JSON olarak döner |
| POST | `/Oneri/ModeliEgit` | Modeli yeniden eğitir (sadece `Admin` rolü) |
| GET | `/IzlemeListesi` | İzleme listesi sayfası |
| GET | `/api/izleme-listesi` | İzleme listesini JSON olarak döner |
| POST | `/IzlemeListesi/Ekle`, `/Cikar`, `/Izlendi` | Liste işlemleri (form ile, CSRF korumalı) |

Yönetici paneli (Kişi 4) modeli yeniden eğitmek için `IRecommendationService.ModeliEgitAsync()` metodunu doğrudan çağırabilir.

## Kurulum notu

Yeni tablolar için veritabanını güncelleyin:

```
dotnet ef database update --project CineSense.Data --startup-project CineSense.Web
```

Model ilk öneri isteğinde otomatik eğitilir (birkaç saniye sürer) ve `bin/.../Model/oneri-model.json` dosyasına kaydedilir. Bu dosya silinirse bir sonraki istekte yeniden eğitilir.

MF modeli saf C# ile yazıldığından ek NuGet paketi gerekmez. Windows, macOS (Apple Silicon dahil) ve Linux'ta aynı şekilde çalışır.
