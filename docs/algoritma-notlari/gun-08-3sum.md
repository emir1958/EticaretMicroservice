# Gün 8 — 3Sum (LeetCode #15)

**Kalıp:** Sıralama + Two Pointers (Two Sum II'nin üstüne)

## Problem
Dizideki toplamı 0 olan, tekrarsız tüm üçlüleri dön.

## Yaklaşım
1. Diziyi sırala.
2. `i` döngüsü ile bir eleman sabitle.
3. Kalan kısımda `Two Sum II` gibi `l` ve `r` ile hedef `-nums[i]`'yi ara.
4. Tekrarları atlamak için `i`, `l`, `r` üzerinde aynı değeri geçme.

```csharp
public IList<IList<int>> ThreeSum(int[] nums)
{
    Array.Sort(nums);
    var result = new List<IList<int>>();

    for (int i = 0; i < nums.Length - 2; i++)
    {
        if (i > 0 && nums[i] == nums[i - 1]) continue;

        int l = i + 1, r = nums.Length - 1;
        while (l < r)
        {
            int sum = nums[i] + nums[l] + nums[r];

            if (sum == 0)
            {
                result.Add(new List<int> { nums[i], nums[l], nums[r] });
                while (l < r && nums[l] == nums[l + 1]) l++;
                while (l < r && nums[r] == nums[r - 1]) r--;
                l++;
                r--;
            }
            else if (sum < 0) l++;
            else r--;
        }
    }

    return result;
}
```

## Karmaşıklık
- Zaman: O(n²) (sıralama O(n log n) bunun altında kalır)
- Bellek: O(1) ek alan (sonuç hariç)

## Tuzaklar
- Tekrarlı üçlü üretmek: sıralamadan sonra tekrar kontrolü şart.
- `nums.Length - 2` sınırını unutmak: son iki elemanla üçlü kurulamaz.

## Kendine sorular
- Hedef 0 yerine `k` olsaydı neler değişirdi? (Cevap: hedef `k - nums[i]` olur, geri kalan mantık aynı.)

## Tekrar
D+1, D+3, D+7.
