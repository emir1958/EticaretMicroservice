# Gün 13 — Valid Parentheses (LeetCode #20)

**Kalıp:** Stack (eşleştirme)

## Problem
`()[]{}` karakterlerinden oluşan string'in parantezleri doğru eşleşiyor mu?

## Yaklaşım
- Açılan parantezi stack'e koy.
- Kapanan parantez gelince, stack'in tepesi onun karşılığı mı kontrol et.
- Bitişte stack boş olmalı.

```csharp
public bool IsValid(string s)
{
    var stack = new Stack<char>();
    var pairs = new Dictionary<char, char>
    {
        [')'] = '(',
        [']'] = '[',
        ['}'] = '{'
    };

    foreach (var c in s)
    {
        if (pairs.ContainsKey(c))
        {
            if (stack.Count == 0 || stack.Pop() != pairs[c])
                return false;
        }
        else
        {
            stack.Push(c);
        }
    }

    return stack.Count == 0;
}
```

## Neden stack?
En son açılan parantez, ilk kapanması gereken parantezdir (LIFO). Bu, iç içe yapının doğal modelidir.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(n)

## Tuzaklar
- `stack.Count == 0` kontrolünü unutmak: `Pop` boş stack'te exception fırlatır.
- Bitişte stack'in boş olup olmadığını kontrol etmemek: `"((("` gibi girdiler.

## Kendine sorular
- Karakter sayısı sadece tek bir parantez çeşidiyle sınırlı olsaydı stack yerine ne kullanabilirdin? (Cevap: sadece bir sayaç, ama çeşitlilik varsa stack gerekir.)

## Tekrar
D+1, D+3, D+7.
