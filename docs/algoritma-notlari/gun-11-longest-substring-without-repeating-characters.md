# Gün 11 — Longest Substring Without Repeating Characters (LeetCode #3)

**Kalıp:** Sliding Window (değişken boyutlu pencere)

## Problem
Tekrar etmeyen en uzun alt string'in uzunluğunu bul.

## Yaklaşım
Bir pencere `[l, r]` tutulur. `r` sağa ilerledikçe karakteri pencereye ekle. Karakter zaten pencerede varsa, `l`'yi tekrarın bir sonrasına kaydır.

`Dictionary<char,int>` ile her karakterin son görüldüğü indeksi tut; `l`'yi tekrarın son konumunun bir sonrasına atla (while döngüsü yerine tek adım).

```csharp
public int LengthOfLongestSubstring(string s)
{
    var lastIndex = new Dictionary<char, int>();
    int l = 0, best = 0;

    for (int r = 0; r < s.Length; r++)
    {
        if (lastIndex.TryGetValue(s[r], out int prev) && prev >= l)
            l = prev + 1;

        lastIndex[s[r]] = r;
        best = Math.Max(best, r - l + 1);
    }

    return best;
}
```

## Neden `prev >= l` kontrolü?
Sözlükte eski bir indeks kalmış olabilir ama o karakter artık pencerenin dışında. Bu kontrol olmadan `l` geri giderdi.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(min(n, alfabe))

## Tuzaklar
- `prev >= l` kontrolünü unutmak.
- Pencereyi tekrar eden karakter bulunca tek tek küçültmek: çalışır ama genellikle O(n²)'ye varabilir; sözlük ile tek adımda atlamak daha iyi.

## Kendine sorular
- Alfabe ASCII değilse `Dictionary` yerine ne kullanırsın? (Cevap: zaten `Dictionary` kullanıyoruz, değişmez.)

## Tekrar
D+1, D+3, D+7.
