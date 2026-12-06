# Gün 5 — Top K Frequent Elements (LeetCode #347)

**Kalıp:** Frekans sayımı + bucket sort (veya heap)

## Problem
Dizideki en sık geçen `k` elemanı dön.

## Adım 1: Frekansları say
`Dictionary<int,int>` ile her değerin kaç kez geçtiğini say.

## Adım 2a: Bucket sort — O(n)
Frekans en fazla `n` olabilir. Her frekans için bir liste tut: `buckets[f]` = frekansı `f` olan değerler. Sondan başlayıp `k` eleman topla.

```csharp
public int[] TopKFrequent(int[] nums, int k)
{
    var counts = new Dictionary<int, int>();
    foreach (var n in nums)
        counts[n] = counts.GetValueOrDefault(n) + 1;

    var buckets = new List<int>[nums.Length + 1];
    foreach (var (value, freq) in counts)
    {
        buckets[freq] ??= new List<int>();
        buckets[freq].Add(value);
    }

    var result = new List<int>();
    for (int f = buckets.Length - 1; f >= 0 && result.Count < k; f--)
    {
        if (buckets[f] != null)
            result.AddRange(buckets[f]);
    }

    return result.Take(k).ToArray();
}
```

## Adım 2b: Min heap — O(n log k)
`PriorityQueue<int,int>` ile boyutu `k` olan min heap tut. Yeni frekans heap'in tepesinden büyükse tepeyi at. Kod daha kısa, bellek O(k).

## Karmaşıklık
- Bucket: Zaman O(n), Bellek O(n)
- Heap: Zaman O(n log k), Bellek O(n + k)

## Tuzaklar
- Tüm değerleri frekansa göre sıralamak O(n log n) olur. Soru daha iyisini ister; bucket veya heap ile sor.
- `GetValueOrDefault` için `System.Collections.Generic` içinde olduğundan emin ol (.NET Core 2.0+).

## Kendine sorular
- Heap yaklaşımında neden max heap değil de min heap tutarız? (Cevap: en küçük frekansı hızlı atıp k en büyüğü tutmak için.)

## Tekrar
D+1, D+3, D+7.
