# Gün 37 — Permutations (LeetCode #46)

**Kalıp:** Backtracking (kullanılmış işaretleri ile)

## Problem
Farklı elemanlı bir dizinin tüm permütasyonlarını dön.

## Yaklaşım
Her adımda henüz kullanılmamış bir elemanı seç, `used` ile işaretle, recursion yap, sonra geri al. Yol uzunluğu `n` olunca sonucu ekle.

```csharp
public IList<IList<int>> Permute(int[] nums)
{
    var result = new List<IList<int>>();
    var current = new List<int>();
    var used = new bool[nums.Length];

    Backtrack(nums, used, current, result);
    return result;
}

private static void Backtrack(int[] nums, bool[] used, List<int> current, List<IList<int>> result)
{
    if (current.Count == nums.Length)
    {
        result.Add(new List<int>(current));
        return;
    }

    for (int i = 0; i < nums.Length; i++)
    {
        if (used[i]) continue;

        used[i] = true;
        current.Add(nums[i]);
        Backtrack(nums, used, current, result);
        current.RemoveAt(current.Count - 1);
        used[i] = false;
    }
}
```

## Subsets ile fark
Subsets'te `start` ile ileri gidiyorduk (sıra önemsiz). Permutations'ta her seviyede tüm elemanlara bakarız, çünkü sıra önemli.

## Karmaşıklık
- Zaman: O(n · n!)
- Bellek: O(n) recursion

## Tuzaklar
- `used[i] = false` ile geri almayı unutmak.
- Kopya almadan eklemek (Gün 36'daki gibi).

## Kendine sorular
- Tekrarlı elemanlı dizide permütasyon nasıl üretilir? (Cevap: sort + aynı değeri aynı seviyede bir kez kullanmak.)

## Tekrar
D+1, D+3, D+7.
