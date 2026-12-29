# Gün 14 — Min Stack (LeetCode #155)

**Kalıp:** Yardımcı stack ile O(1) minimum

## Problem
`push`, `pop`, `top` ve `getMin` işlemleri O(1) zamanda çalışmalı.

## Yaklaşım
İki stack tut:
- `stack`: asıl değerler.
- `minStack`: her noktada şu ana kadarki minimum. `push` edilen değer `minStack`'in tepesinden küçük veya eşitse onu da `minStack`'e koy.

`pop` yapılırken değer `minStack`'in tepesiyle aynıysa, `minStack`'ten de çıkar.

```csharp
public class MinStack
{
    private readonly Stack<int> _stack = new();
    private readonly Stack<int> _minStack = new();

    public void Push(int val)
    {
        _stack.Push(val);

        if (_minStack.Count == 0 || val <= _minStack.Peek())
            _minStack.Push(val);
    }

    public void Pop()
    {
        int val = _stack.Pop();

        if (val == _minStack.Peek())
            _minStack.Pop();
    }

    public int Top() => _stack.Peek();

    public int GetMin() => _minStack.Peek();
}
```

## Neden `<=`?
Aynı minimum birden fazla kez push edilebilir. `<` kullansaydık bir `pop` minimumu yanlışlıkla silerdi.

## Karmaşıklık
- Her işlem: O(1) zaman, O(n) bellek

## Tuzaklar
- `<` ile `<=` farkı (yukarıda).
- Boş stack'te `Peek`/`Pop`: soru genelde geçerli kullanım garanti eder, ama mülakatta sor.

## Kendine sorular
- Min yerine max istenseydi ne değişirdi? (Cevap: karşılaştırma yönü.)

## Tekrar
D+1, D+3, D+7. Hafta 2 bitti: Gün 8-14'ü bir kez gözden geçir.
