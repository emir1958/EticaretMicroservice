# Gün 21 — Merge Two Sorted Lists (LeetCode #21)

**Kalıp:** İki pointer ile birleştirme + dummy node

## Problem
İki sıralı bağlı listeyi tek sıralı liste olarak birleştir.

## Yaklaşım
Sahte bir `dummy` düğümle başla, sonucu ona bağla. Her adımda iki listenin başından küçük olanı al.

```csharp
public ListNode MergeTwoLists(ListNode list1, ListNode list2)
{
    var dummy = new ListNode();
    var tail = dummy;

    while (list1 != null && list2 != null)
    {
        if (list1.val <= list2.val)
        {
            tail.next = list1;
            list1 = list1.next;
        }
        else
        {
            tail.next = list2;
            list2 = list2.next;
        }
        tail = tail.next;
    }

    tail.next = list1 ?? list2;

    return dummy.next;
}
```

## Dummy node neden?
Sonucun baş düğümünü özel durum olarak ele almak zorunda kalmazsın. Kod daha temiz olur.

## Karmaşıklık
- Zaman: O(n + m)
- Bellek: O(1) ek alan (düğümler yeniden bağlanır)

## Tuzaklar
- `tail.next = list1 ?? list2` satırını unutmak: kalan elemanlar kaybolur.
- Yeni düğümler oluşturup değer kopyalamak da çalışır ama gereksiz bellek harcar.

## Kendine sorular
- İki liste yerine `k` liste olsaydı ne yapardın? (Cevap: min heap ile birleştirme, ya da bölme ile ikili birleştirme.)

## Tekrar
D+1, D+3, D+7. Hafta 3 bitti: Gün 15-21'i bir kez gözden geçir.
