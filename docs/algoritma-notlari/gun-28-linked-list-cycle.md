# Gün 28 — Linked List Cycle (LeetCode #141)

**Kalıp:** Fast & slow pointer (Floyd)

## Problem
Bağlı listede döngü var mı?

## Yaklaşım
İki pointer: `slow` her adımda 1, `fast` 2 ilerler. Döngü varsa `fast` bir gün `slow`'a yetişir.

```csharp
public bool HasCycle(ListNode head)
{
    var slow = head;
    var fast = head;

    while (fast != null && fast.next != null)
    {
        slow = slow.next;
        fast = fast.next.next;

        if (slow == fast) return true;
    }

    return false;
}
```

## Neden çalışıyor?
Döngü içinde `fast`, `slow`'u her adımda 1 düğüm yaklaştırır. Mesafe azalır ve sonunda eşleşirler.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(1) — hash set gerekmez

## Tuzaklar
- `fast.next` kontrolünü atlamak: `fast.next.next` `null` referansına düşer.
- Değer karşılaştırması yapmak: aynı değerli farklı düğümler olabilir; referans karşılaştırması `==` burada doğru.

## Kendine sorular
- Döngünün başlangıç düğümünü nasıl bulursun? (Cevap: eşleşmeden sonra birini başa al, ikisi de birer adım ilerlesin; tekrar buluştukları yer başlangıçtır.)

## Tekrar
D+1, D+3, D+7. Hafta 4 bitti: Gün 22-28'i bir kez gözden geçir.
