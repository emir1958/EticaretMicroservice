# Gün 6 — Valid Palindrome (LeetCode #125)

**Kalıp:** Two Pointers (iki uçtan)

## Problem
String'i küçük-büyük harf farkını ve harf/rakam olmayan karakterleri yok sayarak palindrom kontrolü yap.

## Yaklaşım
Sol (`l`) ve sağ (`r`) pointer'ı uçlardan içeri doğru ilerlet.
- Harf/rakam olmayanı atla.
- İkisini küçük harfe çevirip karşılaştır. Farklıysa `false`.

```csharp
public bool IsPalindrome(string s)
{
    int l = 0, r = s.Length - 1;

    while (l < r)
    {
        if (!char.IsLetterOrDigit(s[l])) { l++; continue; }
        if (!char.IsLetterOrDigit(s[r])) { r--; continue; }

        if (char.ToLowerInvariant(s[l]) != char.ToLowerInvariant(s[r]))
            return false;

        l++;
        r--;
    }

    return true;
}
```

## Neden `ToLowerInvariant`?
Kültüre bağlı dönüşümler (ör. Türkçe'de `I`/`ı`) farklı sonuç verebilir. Karşılaştırmada invariant kültür kullanmak öngörülebilir davranış sağlar. Bu, C# için iyi bir alışkanlık.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1) — yeni string üretilmiyor

## Tuzaklar
- `ToLower()` + `Regex` ile yeni string üretmek çalışır ama gereksiz bellek harcar. Mülakatta pointer tercih edilir.
- `l < r` yerine `l <= r` yazmak: tek karakterlik durumda sorun çıkarmaz ama döngü mantığını bulanıklaştırır.

## Kendine sorular
- Girdi çok uzun ve stream olarak gelseydi ne yapardın? (Cevap: sondan okuyabilmek için tüm veriyi tutmak gerekir; bu bir tartışma konusu.)

## Tekrar
D+1, D+3, D+7.
