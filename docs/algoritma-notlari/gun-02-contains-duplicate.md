# Gün 2 — Contains Duplicate (LeetCode #217)

**Kalıp:** HashSet ile tekrar kontrolü

## Problem
Dizide herhangi bir değer en az iki kez geçiyorsa `true`, yoksa `false` dön.

## Brute force — O(n²)
Her çifti karşılaştır.

## Optimal yaklaşım — O(n)
`HashSet<int>.Add` metodu eklenen değer daha önce yoksa `true`, varsa `false` döner. Bu dönüş değeri tekrarı kontrol etmek için yeterli.

```csharp
public bool ContainsDuplicate(int[] nums)
{
    var set = new HashSet<int>();

    foreach (var n in nums)
    {
        if (!set.Add(n))
            return true;
    }

    return false;
}
```

## Alternatif — O(n log n) zaman, O(1) ek bellek
Diziyi sırala, komşu elemanları karşılaştır. Bellek kısıtı varsa bu yol kullanılır. Mülakatta iki yaklaşımı da söyleyebilmek artı.

## Karmaşıklık
- HashSet: Zaman O(n), Bellek O(n)
- Sıralama: Zaman O(n log n), Bellek O(1) (sıralama algoritmasına göre değişir)

## Tuzaklar
- `Contains` + `Add` ikilisi iki arama yapar. `Add`in dönüş değerini kullan.

## Kendine sorular
- Değerler 0 ile 100 arasında olsaydı hangi veri yapısı daha uygun olurdu? (Cevap: `bool[101]` gibi bir dizi)

## Tekrar
D+1, D+3, D+7.
