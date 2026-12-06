# Gün 18 — Search in Rotated Sorted Array (LeetCode #33)

**Kalıp:** Binary Search varyasyonu (bir yarı her zaman sıralı)

## Problem
Başta sıralı bir dizi döndürülmüş (`[4,5,6,7,0,1,2]`). Sıralı ve benzersiz değerlerde `target`'ın indeksini bul, yoksa `-1`.

## Yaklaşım
Her `mid` için **sol yarı mı yoksa sağ yarı mı sıralı** kontrol et. Sonra `target` o sıralı yarının içinde mi bak.

```csharp
public int Search(int[] nums, int target)
{
    int lo = 0, hi = nums.Length - 1;

    while (lo <= hi)
    {
        int mid = lo + (hi - lo) / 2;

        if (nums[mid] == target) return mid;

        if (nums[lo] <= nums[mid])
        {
            // sol yarı sıralı
            if (nums[lo] <= target && target < nums[mid]) hi = mid - 1;
            else lo = mid + 1;
        }
        else
        {
            // sağ yarı sıralı
            if (nums[mid] < target && target <= nums[hi]) lo = mid + 1;
            else hi = mid - 1;
        }
    }

    return -1;
}
```

## Mantık
Her adımda diziyi iki yarıya böldüğünde biri kesinlikle sıralıdır. Sıralı yarının sınırlarına bakarak `target` orada mı, değil mi karar verilir.

## Karmaşıklık
- Zaman: O(log n)
- Bellek: O(1)

## Tuzaklar
- `<` ve `<=` sınırlarını karıştırmak. Test ederek doğrula: `[1]` ve `target = 1`.
- Sıralı yarıyı kontrol etmeden doğrudan `target` karşılaştırması yapmak.

## Kendine sorular
- Dizide tekrarlı değerler olsaydı `nums[lo] == nums[mid]` durumunda ne olurdu? (Cevap: sıralılık belirsizleşir, O(n)'e düşebilir; bu varyasyon ayrı bir sorudur.)

## Tekrar
D+1, D+3, D+7.
