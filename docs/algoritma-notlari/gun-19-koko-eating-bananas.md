# Gün 19 — Koko Eating Bananas (LeetCode #875)

**Kalıp:** Binary Search on Answer (cevap uzayında arama)

## Problem
`piles[i]` her yığındaki muz sayısı. Koko saatte `k` muz yer; yığın `k`'den azsa o saatte bir yığını tamamlar, sonraki yığına geçmez. `h` saat içinde tüm muzları bitirmek için en küçük `k`'yi bul.

## Anahtar fikir
- `k` arttıkça süre azalır (monoton).
- Bu yüzden `k` için **ikili arama** yapabiliriz.
- Bir `k` için süreyi hesapla: her yığın için `ceil(p / k)` saat.

```csharp
public int MinEatingSpeed(int[] piles, int h)
{
    int lo = 1, hi = piles.Max();

    while (lo < hi)
    {
        int mid = lo + (hi - lo) / 2;

        if (HoursNeeded(piles, mid) <= h)
            hi = mid;
        else
            lo = mid + 1;
    }

    return lo;
}

private static long HoursNeeded(int[] piles, int k)
{
    long hours = 0;
    foreach (var p in piles)
        hours += (p + k - 1) / k;

    return hours;
}
```

## Neden `long`?
Saat toplamı `int` sınırını aşabilir. Bu, mülakatta sorulabilecek bir "taşma" tuzağı.

## Neden `lo < hi`?
Burada cevabı bulmak istiyoruz, `hi` her zaman uygun olan ilk `k`'dir. Döngü `lo == hi` olunca biter ve `lo` sonuçtur.

## Karmaşıklık
- Zaman: O(n · log(max(piles)))
- Bellek: O(1)

## Tuzaklar
- `p / k` yerine `Math.Ceiling` ile double kullanmak: kayan nokta hataları. `(p + k - 1) / k` tam sayı tekniği güvenli.
- `lo`'yu 0'dan başlatmak: `k = 0` bölme hatası verir.

## Kendine sorular
- Bu kalıp hangi tür sorularda işe yarar? (Cevap: "en küçük/en büyük X öyle ki koşul sağlansın" ve koşul monoton ise.)

## Tekrar
D+1, D+3, D+7.
