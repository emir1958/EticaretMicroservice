# Gün 15 — Daily Temperatures (LeetCode #739)

**Kalıp:** Monotonic stack (monoton azalan stack)

## Problem
Her gün için, daha sıcak bir gün gelene kadar kaç gün beklemek gerektiğini dön. Yoksa `0`.

## Brute force — O(n²)
Her gün için ileriye bak.

## Optimal — O(n)
Stack'te **indeksleri** tut, sıcaklıkları azalan sırada. Yeni gün, stack tepesindeki günden sıcaksa tepeyi çıkar ve aradaki farkı yaz. Her index en fazla bir kez push ve pop edilir.

```csharp
public int[] DailyTemperatures(int[] temperatures)
{
    int n = temperatures.Length;
    var result = new int[n];
    var stack = new Stack<int>();

    for (int i = 0; i < n; i++)
    {
        while (stack.Count > 0 && temperatures[i] > temperatures[stack.Peek()])
        {
            int prev = stack.Pop();
            result[prev] = i - prev;
        }

        stack.Push(i);
    }

    return result;
}
```

## Neden stack'te indeks?
Gün farkı için indeks lazım. Sıcaklığa `Peek` ile erişiyoruz.

## Karmaşıklık
- Zaman: O(n) (amortized, her index bir kez push/pop)
- Bellek: O(n)

## Tuzaklar
- Stack'e sıcaklık yerine indeks koymamak: gün farkını hesaplayamazsın.
- `result` varsayılan `0` ile başlar; bulunamayan günler otomatik olarak `0` kalır.

## Kendine sorular
- Bu kalıba "monotonic stack" denmesinin sebebi nedir? (Cevap: stack içeriği her zaman monoton sıralı kalır.)

## Tekrar
D+1, D+3, D+7.
