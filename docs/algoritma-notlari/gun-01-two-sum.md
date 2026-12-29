# Gün 1 — Two Sum (LeetCode #1)

**Kalıp:** HashMap ile tamamlayıcı arama
**Tarih:** 2026-12-04 (bugün)

## Problem
Bir `nums` dizisi ve `target` verilir. Toplamı `target` eden iki elemanın indekslerini bul. Her girdide tek bir çözüm vardır, aynı elemanı iki kez kullanamazsın.

## Brute force — O(n²)
İki iç içe döngü ile her çifti dene. Çalışır ama büyük dizide yavaştır.

## Optimal yaklaşım — O(n)
Gezerken her elemanın **tamamlayıcısını** (`target - nums[i]`) düşün. Daha önce gördüğün sayıları bir `Dictionary<int,int>` içinde (değer → indeks) tut. Tamamlayıcı sözlükte varsa cevabı bulmuşsun demektir.

```csharp
public int[] TwoSum(int[] nums, int target)
{
    var seen = new Dictionary<int, int>();

    for (int i = 0; i < nums.Length; i++)
    {
        int need = target - nums[i];

        if (seen.TryGetValue(need, out int j))
            return new[] { j, i };

        seen[nums[i]] = i;
    }

    return Array.Empty<int>();
}
```

## Neden sözlüğe önce bakıyoruz, sonra ekliyoruz?
Aynı elemanı iki kez kullanmamak için. `[3, 3]`, `target = 6` örneğinde ilk 3'ü eklemeden önce kontrol etmezsek yanlışlıkla kendisiyle eşleşmeyiz. Sırayla: önce ara, sonra ekle.

## Karmaşıklık
- Zaman: O(n) — tek geçiş, sözlük araması ortalama O(1)
- Bellek: O(n) — sözlük

## Tuzaklar
- Sıralı dizi varsayma. Bu problemde sıralama indeksleri bozar. Sıralı dizi için Two Sum II (Gün 7) var.
- `TryGetValue` kullanımı: `ContainsKey` + indexer yerine tek aramada hem kontrol hem değer alır.

## Mülakatta sesli anlatım
1. "Brute force O(n²). Tamamlayıcıyı hash'te tutarsam tek geçişte O(n) olur."
2. Edge case: boş dizi, aynı değerlerin tekrarı, negatif sayılar.

## Kendine sorular
- Sıralı dizi olsaydı hangi kalıbı kullanırdın? (Cevap: Two Pointers)
- Sözlüğe eklemeyi döngünün başında yapsaydın ne olurdu?

## Tekrar
D+1, D+3, D+7 — tekrar listesine ekle.
