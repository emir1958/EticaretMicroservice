# Gün 16 — Evaluate Reverse Polish Notation (LeetCode #150)

**Kalıp:** Stack ile ifade değerlendirme

## Problem
Ters Lehçe (postfix) ifadesi verilir, tokenlar `+ - * /` ve tam sayılar. Sonucu hesapla.

Örnek: `["2","1","+","3","*"]` → `(2 + 1) * 3 = 9`

## Yaklaşım
- Sayıysa stack'e koy.
- Operatörse son iki sayıyı çek, işlemi uygula, sonucu geri koy.

```csharp
public int EvalRPN(string[] tokens)
{
    var stack = new Stack<int>();

    foreach (var t in tokens)
    {
        if (int.TryParse(t, out int num))
        {
            stack.Push(num);
            continue;
        }

        int b = stack.Pop();
        int a = stack.Pop();

        stack.Push(t switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => a / b,
            _ => throw new ArgumentException($"Bilinmeyen operatör: {t}")
        });
    }

    return stack.Pop();
}
```

## Sıra önemli
`b` önce çıkar, `a` sonra. Çıkarma ve bölme sıralı işlemdir; `a - b` doğru yön.

## C# notu: tamsayı bölme
C#'ta `int / int` sonucu sıfıra doğru kesilir (`-7 / 2 = -3`). Soru bu davranışı ister. Mülakatta bunu açıkça söyle.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(n)

## Tuzaklar
- Operand sırasını ters yazmak (`b - a`).
- `int.TryParse` negatif sayıları da parse eder; `"-"` tek başına parse edilemez, operatör olarak doğru ele alınır.

## Kendine sorular
- Infix (`(2+1)*3`) ifadeyi değerlendirmek için ne gerekir? (Cevap: operatör önceliği ve parantezler için Shunting-yard algoritması.)

## Tekrar
D+1, D+3, D+7.
