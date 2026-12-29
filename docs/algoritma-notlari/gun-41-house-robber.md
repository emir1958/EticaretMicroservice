# Gün 41 — House Robber (LeetCode #198)

**Kalıp:** 1D Dynamic Programming (seçim: al ya da alma)

## Problem
Evler dizisi. Komşu iki evi soymadan en fazla kaç para çalınır?

## Yaklaşım
`dp[i]` = ilk `i+1` eve kadar çalınabilecek en fazla para. Her ev için iki seçenek:
- Bu evi al: `nums[i] + dp[i-2]`
- Alma: `dp[i-1]`

`dp[i] = max(dp[i-1], nums[i] + dp[i-2])`. Yine iki değişkenle tutulabilir.

```csharp
public int Rob(int[] nums)
{
    int prev2 = 0, prev1 = 0;

    foreach (var n in nums)
    {
        int cur = Math.Max(prev1, prev2 + n);
        prev2 = prev1;
        prev1 = cur;
    }

    return prev1;
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1)

## Tuzaklar
- Sadece "bir önceki evi alma" kuralını unutmak; `dp[i-2]` kullanarak bunu yakalıyoruz.
- Boş dizi: döngü çalışmaz, `0` döner.

## Kendine sorular
- Evler halka şeklinde olsaydı (House Robber II) ne yapardın? (Cevap: ilk ve son evi aynı anda alamazsın; iki ayrı aralık için bu DP'yi iki kez çalıştır.)

## Tekrar
D+1, D+3, D+7.
