# Gün 35 — K Closest Points to Origin (LeetCode #973)

**Kalıp:** Heap ile k en küçük (max heap, boyut k)

## Problem
Noktalar `[x, y]` listesi. Orijine en yakın `k` noktayı dön. Mesafe için karekök gerekmez, karesi yeterli.

## Yaklaşım 1: Sıralama — O(n log n)
Mesafeye göre sırala, ilk `k`'yı al. Kısa ama daha yavaş.

```csharp
public int[][] KClosest(int[][] points, int k)
{
    return points.OrderBy(p => p[0] * p[0] + p[1] * p[1]).Take(k).ToArray();
}
```

## Yaklaşım 2: Max heap, boyut k — O(n log k)
En uzak noktayı tepede tut. Yeni nokta tepeden yakınsa, tepeyi at ve yeni noktayı ekle.

```csharp
public int[][] KClosest(int[][] points, int k)
{
    var pq = new PriorityQueue<int[], int>();

    foreach (var p in points)
    {
        int dist = p[0] * p[0] + p[1] * p[1];
        pq.Enqueue(p, -dist);

        if (pq.Count > k)
            pq.Dequeue();
    }

    var result = new int[k][];
    for (int i = 0; i < k; i++)
        result[i] = pq.Dequeue();

    return result;
}
```

## Neden `-dist`?
`PriorityQueue` min heap'tir. Negatif mesafe ile en büyük mesafe tepeye gelir ve atılır.

## Karmaşıklık
- Sıralama: Zaman O(n log n)
- Heap: Zaman O(n log k), Bellek O(k)

## Tuzaklar
- `Math.Sqrt` kullanmak: gereksiz ve kayan nokta hatası getirir. Karşılaştırmada kare yeterli.
- Heap'te tepeyi atmayı unutmak: boyut k'da kalmaz.

## Kendine sorular
- Nokta sayısı çok büyük ve bellek sınırlıysa ne yaparsın? (Cevap: heap yaklaşımı zaten O(k) bellek; ya da quickselect ile ortalama O(n).)

## Tekrar
D+1, D+3, D+7. Hafta 5 bitti: Gün 29-35'i bir kez gözden geçir.
