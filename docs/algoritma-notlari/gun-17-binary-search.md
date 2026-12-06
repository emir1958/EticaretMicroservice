# Gün 17 — Binary Search (LeetCode #704)

**Kalıp:** Binary Search (sıralı dizide)

## Problem
Sıralı `nums` dizisinde `target`'ın indeksini dön, yoksa `-1`.

## Yaklaşım
Aralığı her adımda ikiye böl. `mid` değeri `target`'tan küçükse sol yarıyı at, büyükse sağ yarıyı at.

```csharp
public int Search(int[] nums, int target)
{
    int lo = 0, hi = nums.Length - 1;

    while (lo <= hi)
    {
        int mid = lo + (hi - lo) / 2;

        if (nums[mid] == target) return mid;
        if (nums[mid] < target) lo = mid + 1;
        else hi = mid - 1;
    }

    return -1;
}
```

## Neden `lo + (hi - lo) / 2`?
`(lo + hi) / 2` büyük dizilerde `int` taşmasına yol açabilir. Farkı kullanmak bunu önler. Mülakatta bu detayı söylemek artı.

## `lo <= hi` mı, `lo < hi` mı?
Bu şablonda `<=` kullanılır çünkü aralık kapalıdır: `[lo, hi]`. Her adımda `lo` veya `hi` değiştiği için döngü sonlanır.

## Karmaşıklık
- Zaman: O(log n)
- Bellek: O(1)

## Tuzaklar
- `mid` hesabı (yukarıda).
- `lo = mid` veya `hi = mid` yazarak sonsuz döngüye girmek. Her adımda aralık küçülmeli: `mid + 1` / `mid - 1`.

## Kendine sorular
- Aynı değer birden fazla kez varsa ilk indeksi nasıl bulursun? (Cevap: bulunca durmak yerine sola devam et; Gün 18 ve sonrası için temel.)

## Tekrar
D+1, D+3, D+7.
