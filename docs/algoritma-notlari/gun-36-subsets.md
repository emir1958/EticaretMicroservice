# Gün 36 — Subsets (LeetCode #78)

**Kalıp:** Backtracking (her eleman için dahil et / etme)

## Problem
Farklı elemanlı bir dizinin tüm alt kümelerini (güç kümesi) dön.

## Yaklaşım
Bir `current` listesi ve bir `start` indeksi tut. Her adımda `current`'in bir kopyasını sonuca ekle. Sonra `start`'tan itibaren her elemanı ekle, recursion yap, sonra geri al.

```csharp
public IList<IList<int>> Subsets(int[] nums)
{
    var result = new List<IList<int>>();
    Backtrack(nums, 0, new List<int>(), result);
    return result;
}

private static void Backtrack(int[] nums, int start, List<int> current, List<IList<int>> result)
{
    result.Add(new List<int>(current));

    for (int i = start; i < nums.Length; i++)
    {
        current.Add(nums[i]);
        Backtrack(nums, i + 1, current, result);
        current.RemoveAt(current.Count - 1);
    }
}
```

## Neden `new List<int>(current)`?
`current` referansını eklersen, sonra değişen tüm sonuçlar aynı listeyi gösterir. Kopya zorunlu.

## Backtracking şablonu
1. Seçim yap (`Add`)
2. Recursion
3. Geri al (`RemoveAt`)

## Karmaşıklık
- Zaman: O(n · 2ⁿ)
- Bellek: O(n) recursion, sonuç hariç

## Tuzaklar
- Kopya almadan referans eklemek.
- `RemoveAt` unutmak: sonraki dallar bozulur.

## Kendine sorular
- Dizide tekrar eden değerler olsaydı nasıl önlersin? (Cevap: sort + aynı seviyede tekrarı atlamak; Gün 8'deki mantık.)

## Tekrar
D+1, D+3, D+7.
