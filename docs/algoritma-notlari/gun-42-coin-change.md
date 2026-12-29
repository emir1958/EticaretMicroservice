# Gün 42 — Coin Change (LeetCode #322)

**Kalıp:** 1D DP (minimum, tamamlanabilir alt problem)

## Problem
Madeni para değerleri (`coins`) ve `amount`. Tutarı oluşturmak için en az kaç para gerekir? Oluşturulamazsa `-1`.

## Yaklaşım
`dp[x]` = `x` tutarını oluşturmak için en az para sayısı. `dp[0] = 0`.
Her `x` için, her madeni para `c` için: `dp[x] = min(dp[x], dp[x - c] + 1)`.

Ulaşılamayan değerler için `amount + 1` sentinel değeri kullanılır (en fazla `amount` tane para olabileceği için).

```csharp
public int CoinChange(int[] coins, int amount)
{
    int inf = amount + 1;
    var dp = new int[amount + 1];
    Array.Fill(dp, inf);
    dp[0] = 0;

    for (int x = 1; x <= amount; x++)
    {
        foreach (var c in coins)
        {
            if (c <= x)
                dp[x] = Math.Min(dp[x], dp[x - c] + 1);
        }
    }

    return dp[amount] > amount ? -1 : dp[amount];
}
```

## Neden `amount + 1`?
`int.MaxValue` kullansaydık `dp[x - c] + 1` taşardı. Bu sentinel taşmayı önler.

## Karmaşıklık
- Zaman: O(amount · n), n = madeni para sayısı
- Bellek: O(amount)

## Tuzaklar
- `dp[x - c] + 1` hesabında sentinel kontrolü: `inf` ise yine `inf + 1` olur ama `Math.Min` yüzünden sorun çıkmaz; çıktıda `> amount` ile `-1` döner.
- Sıralama önemsiz burada: tüm tutarlar tüm paralarla denenir.

## Kendine sorular
- Bu DP'yi neden greedy ile çözemeyiz (her zaman en büyük parayı al)? (Cevap: genel madeni para sistemlerinde greedy yanlış olabilir. Örnek: `coins = [1,3,4]`, `amount = 6`.)

## Tekrar
D+1, D+3, D+7. Hafta 6 bitti; tüm notları bir kez gözden geçir.
