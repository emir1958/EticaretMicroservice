# Gün 26 — Lowest Common Ancestor of a BST (LeetCode #235)

**Kalıp:** BST özelliğini kullanma

## Problem
BST'de iki düğümün (`p`, `q`) en düşük ortak atasını bul.

## Yaklaşım
Kökten başla:
- İkisi de mevcut düğümden küçükse, ortak ata soldadır.
- İkisi de büyükse, sağdadır.
- Aksi halde (ayrılıyorlarsa veya biri mevcut düğüm), mevcut düğüm cevaptır.

```csharp
public TreeNode LowestCommonAncestor(TreeNode root, TreeNode p, TreeNode q)
{
    var cur = root;

    while (cur != null)
    {
        if (p.val < cur.val && q.val < cur.val)
            cur = cur.left;
        else if (p.val > cur.val && q.val > cur.val)
            cur = cur.right;
        else
            return cur;
    }

    return null;
}
```

## Neden iteratif?
Her adımda bir yarıyı eliyoruz, recursion'a gerek yok. Bellek O(1).

## Karmaşıklık
- Zaman: O(h)
- Bellek: O(1)

## Tuzaklar
- Bu çözüm normal ikili ağaç için geçerli değil. Normal ağaçta Gün 26 yerine kök-yol karşılaştırması gerekir.
- `p` veya `q`'nun diğerinin atası olabileceğini unutmak: yukarıdaki kod bunu da doğru yakalar.

## Kendine sorular
- Ağaç BST değilse ne yaparsın? (Cevap: iki düğümün yolunu bulup karşılaştırmak, ya da recursion ile her iki tarafta da arama.)

## Tekrar
D+1, D+3, D+7.
