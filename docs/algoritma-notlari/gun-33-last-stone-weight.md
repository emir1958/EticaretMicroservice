# Gün 33 — Last Stone Weight (LeetCode #1046)

**Kalıp:** Max heap (`PriorityQueue`)

## Problem
Taşlar her turda en ağır ikisi çarpışır. Eşitse ikisi de yok olur; değilse fark kalır. Son taş (veya yok) ağırlığını dön.

## Yaklaşım
C#'ın `PriorityQueue<TElement, TPriority>` sınıfı **min heap**'tir. Max heap için önceliği negatifle.

```csharp
public int LastStoneWeight(int[] stones)
{
    var pq = new PriorityQueue<int, int>();
    foreach (var s in stones)
        pq.Enqueue(s, -s);

    while (pq.Count > 1)
    {
        int y = pq.Dequeue();
        int x = pq.Dequeue();

        if (y != x)
            pq.Enqueue(y - x, -(y - x));
    }

    return pq.Count == 1 ? pq.Dequeue() : 0;
}
```

## C# notu
`PriorityQueue` .NET 6 ile geldi. Eski sürümde `SortedSet` veya kendi heap'in gerekir. Projenin hedef sürümüne bakmak iyi bir alışkanlık.

## Karmaşıklık
- Zaman: O(n log n)
- Bellek: O(n)

## Tuzaklar
- Önceliği yazmayı unutmak: `Enqueue(s)` sadece element ister, öncelik ikinci parametredir. Bu kodda ikisi de var.
- Negatif öncelik ile sıralama tersine çevrilir; bunu açıkça yorumla.

## Kendine sorular
- Heap yerine her turda diziyi sıralamak neden yavaştır? (Cevap: her turda O(n log n); heap ile her tur O(log n).)

## Tekrar
D+1, D+3, D+7.
