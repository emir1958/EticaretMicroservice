# Gün 34 — Kth Largest Element in a Stream (LeetCode #703)

**Kalıp:** Boyutu k olan min heap

## Problem
`KthLargest(k, nums)` sınıfı. `Add(val)` çağrıldıkça akıştaki k. en büyük elemanı dön.

## Yaklaşım
Boyutu en fazla `k` olan **min heap** tut. Heap'in tepesi k. en büyük elemandır. Yeni değer tepeden büyükse ekle ve tepeyi at; değilse hiç ekleme.

```csharp
public class KthLargest
{
    private readonly int _k;
    private readonly PriorityQueue<int, int> _heap = new();

    public KthLargest(int k, int[] nums)
    {
        _k = k;
        foreach (var n in nums) Add(n);
    }

    public int Add(int val)
    {
        _heap.Enqueue(val, val);

        if (_heap.Count > _k)
            _heap.Dequeue();

        return _heap.Peek();
    }
}
```

## Neden min heap, max heap değil?
En büyük k elemanı tutuyoruz. Heap'in tepesi bu k'nın **en küçüğü** olmalı ki yeni değer ona göre karşılaştırılsın ve kolayca atılsın.

## Karmaşıklık
- Her `Add`: O(log k)
- Bellek: O(k)

## Tuzaklar
- Max heap tutup tümünü saklamak: bellek ve zaman kötüleşir.
- Constructor'da `Add`'i çağırmak `_k` atanmadan önce olmamalı; burada atama önce yapılır.

## Kendine sorular
- Sıralı liste tutsaydın ekleme maliyeti ne olurdu? (Cevap: O(n) ekleme; heap O(log k).)

## Tekrar
D+1, D+3, D+7.
