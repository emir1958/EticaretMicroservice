# Gün 3 — Valid Anagram (LeetCode #242)

**Kalıp:** Frekans sayımı

## Problem
İki string'in anagram olup olmadığını dön. Anagram: aynı harfler, aynı sayıda, farklı sırada.

## Yaklaşım
1. Uzunluklar farklıysa hemen `false`.
2. Küçük harf (İngilizce) için 26 elemanlı bir sayaç dizisi tut.
3. `s` için artır, `t` için azalt. Sonunda tüm sayaçlar sıfırsa anagram.

```csharp
public bool IsAnagram(string s, string t)
{
    if (s.Length != t.Length)
        return false;

    var counts = new int[26];

    for (int i = 0; i < s.Length; i++)
    {
        counts[s[i] - 'a']++;
        counts[t[i] - 'a']--;
    }

    foreach (var c in counts)
    {
        if (c != 0)
            return false;
    }

    return true;
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1) — sabit 26 eleman

## Alternatif
Her iki string'i sıralayıp karşılaştırmak O(n log n). Daha kısa yazılır ama daha yavaştır.

## Tuzaklar
- Unicode girdi gelirse `int[26]` yetmez. Mülakatta bunu sor: "Girdi sadece küçük İngilizce harf mi?" Genel durumda `Dictionary<char,int>` kullanılır.
- Uzunluk kontrolünü atlamak: yanlış sonuç değil ama gereksiz iş yapılır ve `t[i]` sınır dışına çıkabilir.

## Kendine sorular
- Sayaç yerine iki string'i de sıralasaydın hangi kalıba girerdi? (Cevap: sıralama, bkz. Gün 2 alternatifi)

## Tekrar
D+1, D+3, D+7.
