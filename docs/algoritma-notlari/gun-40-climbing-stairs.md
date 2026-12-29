# Gün 40 — Climbing Stairs (LeetCode #70)

**Kalıp:** 1D Dynamic Programming

## Problem
Merdiven `n` basamak. Her adımda 1 veya 2 basamak çıkabilirsin. Kaç farklı yolla tepeye çıkarsın?

## Yaklaşım
`dp[i]` = `i` basamağa çıkmanın yolu sayısı. `dp[i] = dp[i-1] + dp[i-2]`. Bu Fibonacci'dir.

Sadece son iki değeri tuttuğumuz için bellek O(1).

```csharp
public int ClimbStairs(int n)
{
    if (n <= 2) return n;

    int prev2 = 1, prev1 = 2;

    for (int i = 3; i <= n; i++)
    {
        int cur = prev1 + prev2;
        prev2 = prev1;
        prev1 = cur;
    }

    return prev1;
}
```

## DP adımları (her soruda kullan)
1. Durum tanımı: `dp[i]` ne anlama geliyor?
2. Geçiş: `dp[i]`, önceki durumlardan nasıl hesaplanır?
3. Başlangıç: `dp[1]`, `dp[2]`.
4. Cevap: hangi değer?

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1)

## Tuzaklar
- `n = 1` ve `n = 2` sınır durumları (kodda `n <= 2` ile ele alındı).
- `dp` dizisi kurmak yerine değişken kullanmak mümkün; mülakatta önce diziyle çözüp sonra optimize etmek iyi bir akış.

## Kendine sorular
- Adım boyu 1, 2 veya 3 olsaydı ne olurdu? (Cevap: üç önceki değer, aynı mantık.)

## Tekrar
D+1, D+3, D+7.
