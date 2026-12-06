# Gün 20 — Reverse Linked List (LeetCode #206)

**Kalıp:** Pointer manipülasyonu

## Problem
Tek bağlı listeyi ters çevir ve yeni başı dön.

Liste düğümü LeetCode'da hazır gelir:
```csharp
public class ListNode
{
    public int val;
    public ListNode next;
    public ListNode(int val = 0, ListNode next = null)
    {
        this.val = val;
        this.next = next;
    }
}
```

## Yaklaşım (iteratif)
Üç pointer tut: `prev` (null), `curr` (baş), ve sıradaki düğüm için `next`. Her adımda `curr.next`'i `prev`'e çevir, sonra üçünü bir ileri kaydır.

```csharp
public ListNode ReverseList(ListNode head)
{
    ListNode prev = null;
    ListNode curr = head;

    while (curr != null)
    {
        ListNode next = curr.next;
        curr.next = prev;
        prev = curr;
        curr = next;
    }

    return prev;
}
```

## Sıra neden önemli?
`curr.next = prev` yapmadan önce `next`'i saklamazsan kalan liste kaybolur. Bu, bağlı liste sorularında en sık yapılan hatadır.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1) (iteratif)

## Tuzaklar
- `next`'i saklamadan bağı değiştirmek.
- `head == null` kontrolü: döngü zaten boş listede çalışmaz, `prev = null` döner, bu doğru sonuç.

## Kendine sorular
- Recursive çözüm nasıl olur ve bellek maliyeti nedir? (Cevap: O(n) çağrı yığını.)

## Tekrar
D+1, D+3, D+7.
