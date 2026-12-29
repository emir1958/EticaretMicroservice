# Gün 9 — Container With Most Water (LeetCode #11)

**Kalıp:** Two Pointers (uçlardan daralt)

## Problem
Yükseklik dizisindeki iki çizgi arasında tutulabilecek en büyük su alanını bul. Alan = `min(h[l], h[r]) * (r - l)`.

## Brute force — O(n²)
Tüm çiftleri dene.

## Optimal yaklaşım — O(n)
`l = 0`, `r = n - 1` ile başla. Her adımda alanı hesapla. Sonra **kısa olan tarafı** içeri al, çünkü kısa kenar alanı sınırlar. Kısa tarafı içeri almak, genişliği azaltır ama bir şekilde daha uzun bir kenar bulma şansı verir. Uzun kenarı içeri almak alanı kesinlikle düşürür.

```csharp
public int MaxArea(int[] height)
{
    int l = 0, r = height.Length - 1, best = 0;

    while (l < r)
    {
        int area = Math.Min(height[l], height[r]) * (r - l);
        best = Math.Max(best, area);

        if (height[l] < height[r]) l++;
        else r--;
    }

    return best;
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1)

## Tuzaklar
- Alanı `int` taşması için kontrol et: çok büyük yükseklik ve genişlikte `int` yetmeyebilir. LeetCode kısıtları için `int` yeterli ama mülakatta sor.
- Eşitlikte hangi tarafın hareket ettiği önemsiz; ikisi de doğru.

## Kendine sorular
- Neden iki uçtan başlamak mantıklı? (Cevap: en geniş tabandan başlayıp genişliği azaltarak sadece umut verici durumlara bakıyoruz.)

## Tekrar
D+1, D+3, D+7.
