# Gün 7 — Two Sum II, Input Array Is Sorted (LeetCode #167)

**Kalıp:** Sıralı dizide Two Pointers

## Problem
Küçükten büyüğe sıralı bir dizide toplamı `target` olan iki elemanın **1 tabanlı** indekslerini dön. Ek bellek kullanma.

## Yaklaşım
Dizi sıralı olduğu için HashMap'e gerek yok.
- `l = 0`, `r = n - 1`
- Toplam `target`'tan küçükse `l++` (toplamı artır)
- Büyükse `r--` (toplamı azalt)

```csharp
public int[] TwoSum(int[] numbers, int target)
{
    int l = 0, r = numbers.Length - 1;

    while (l < r)
    {
        int sum = numbers[l] + numbers[r];

        if (sum == target)
            return new[] { l + 1, r + 1 };

        if (sum < target) l++;
        else r--;
    }

    return Array.Empty<int>();
}
```

## Neden çalışıyor?
Sıralı dizide `numbers[l]` artarsa toplam artar, `numbers[r]` azalırsa toplam azalır. Her adımda bir çifti güvenle eleyebilirsin.

## Karşılaştırma (Gün 1 ile)
| | Gün 1 (Two Sum) | Gün 7 (Two Sum II) |
|---|---|---|
| Sıralı mı? | Hayır | Evet |
| Yaklaşım | HashMap | Two Pointers |
| Bellek | O(n) | O(1) |

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1)

## Tuzaklar
- 0 tabanlı yerine 1 tabanlı indeks döndürmeyi unutmak.

## Kendine sorular
- Dizi sıralı değilse ne yaparsın? (Cevap: ya HashMap (Gün 1), ya da sıralayıp O(n log n) ile iki pointer.)

## Tekrar
D+1, D+3, D+7. Hafta 1 bitti: Gün 1-7'yi bir kez de sırayla gözden geçir.
