# Gün 10 — Best Time to Buy and Sell Stock (LeetCode #121)

**Kalıp:** Tek geçiş, running minimum

## Problem
Fiyat dizisinde bir kez al, sonra daha sonraki bir günde sat. En büyük kârı dön.

## Yaklaşım
Gezerken şu ana kadarki **en düşük fiyatı** tut. Her gün, o fiyattan satmanın kârını hesapla ve en büyüğünü sakla.

```csharp
public int MaxProfit(int[] prices)
{
    int minPrice = int.MaxValue;
    int best = 0;

    foreach (var p in prices)
    {
        minPrice = Math.Min(minPrice, p);
        best = Math.Max(best, p - minPrice);
    }

    return best;
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1)

## Tuzaklar
- Kârı negatif olarak tutma: `best` 0'dan başlar, "hiç işlem yapma" durumunu temsil eder.
- Satışı alıştan önce yapmak: sadece ileri yöne bakarsın, minimum her zaman önceki günlerden gelir.

## Kendine sorular
- İşlem sayısı sınırsız olsaydı algoritma nasıl değişirdi? (Cevap: düşüş-artış çiftlerini toplarsın, bkz. sonraki sorular.)

## Tekrar
D+1, D+3, D+7.
