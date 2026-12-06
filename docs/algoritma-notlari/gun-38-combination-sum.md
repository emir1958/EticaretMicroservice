# Gün 38 — Combination Sum (LeetCode #39)

**Kalıp:** Backtracking + budama

## Problem
Farklı pozitif adaylar (`candidates`) ve `target`. Toplamı `target` olan tüm kombinasyonları dön. Her aday sınırsız kullanılabilir.

## Yaklaşım
`start` ile ileri gid (aynı kombinasyonların farklı sıralarını üretmemek için). Kalan hedef `0`'a inerse sonuca ekle. Negatif olursa dal kesilir.

```csharp
public IList<IList<int>> CombinationSum(int[] candidates, int target)
{
    Array.Sort(candidates);
    var result = new List<IList<int>>();
    Backtrack(candidates, target, 0, new List<int>(), result);
    return result;
}

private static void Backtrack(int[] cand, int remaining, int start, List<int> current, List<IList<int>> result)
{
    if (remaining == 0)
    {
        result.Add(new List<int>(current));
        return;
    }

    for (int i = start; i < cand.Length; i++)
    {
        if (cand[i] > remaining) break;

        current.Add(cand[i]);
        Backtrack(cand, remaining - cand[i], i, current, result);
        current.RemoveAt(current.Count - 1);
    }
}
```

## Neden `i` (ve `i + 1` değil)?
Aynı elemanın tekrar kullanılmasına izin verildiği için recursion'a aynı `i` gönderilir.

## Budama
Dizi sıralı. `cand[i] > remaining` ise sonrakiler de büyük olur; `break` yeterli.

## Karmaşıklık
- Zaman: Üstel, yaklaşık O(n^(target/min))
- Bellek: O(target / min) yığın

## Tuzaklar
- `i + 1` yazmak: aynı elemanın tekrar kullanımı kaybolur.
- Budama yapmadan döngü: gereksiz dallar.

## Kendine sorular
- Her aday en fazla bir kez kullanılabilseydi (Combination Sum II) ne değişirdi? (Cevap: recursion'a `i + 1` gönderilir ve tekrar eden değerler atlanır.)

## Tekrar
D+1, D+3, D+7.
