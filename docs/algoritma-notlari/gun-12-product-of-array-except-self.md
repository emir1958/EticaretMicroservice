# Gün 12 — Product of Array Except Self (LeetCode #238)

**Kalıp:** Prefix / suffix çarpımı

## Problem
Her `i` için, `nums[i]` hariç diğer tüm elemanların çarpımını dön. Bölme kullanma, O(n) zaman.

## Yaklaşım
İki geçiş:
1. **Soldan sağa:** `result[i]` = `nums[0..i-1]` çarpımı (prefix).
2. **Sağdan sola:** Çalışan bir `suffix` çarpımı ile `result[i]`'yi çarp (`nums[i+1..n-1]`).

Ek bir dizi açmadan sadece sonuç dizisi kullanılır.

```csharp
public int[] ProductExceptSelf(int[] nums)
{
    int n = nums.Length;
    var result = new int[n];

    result[0] = 1;
    for (int i = 1; i < n; i++)
        result[i] = result[i - 1] * nums[i - 1];

    int suffix = 1;
    for (int i = n - 1; i >= 0; i--)
    {
        result[i] *= suffix;
        suffix *= nums[i];
    }

    return result;
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1) ek alan (çıktı dizisi hariç)

## Tuzaklar
- Bölme ile çözmek: `0` varsa bozulur ve soru bunu özellikle istemez.
- Prefix ve suffix'i ayrı diziler olarak tutmak: çalışır ama fazladan bellek harcanır.

## Kendine sorular
- Tek bir `0` ve birden fazla `0` durumlarını kodun nasıl ele aldığını açıkla. (Cevap: prefix/suffix çarpımı sıfırı doğal olarak taşır.)

## Tekrar
D+1, D+3, D+7.
