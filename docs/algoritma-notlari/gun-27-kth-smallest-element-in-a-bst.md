# Gün 27 — Kth Smallest Element in a BST (LeetCode #230)

**Kalıp:** Inorder traversal (sıralı gezinti)

## Problem
BST'de `k`. en küçük elemanı bul (1 tabanlı).

## Yaklaşım
BST'nin inorder (sol-kök-sağ) gezinisi değerleri artan sırada verir. Sayaçla `k`. elemanda dur.

```csharp
public int KthSmallest(TreeNode root, int k)
{
    var stack = new Stack<TreeNode>();
    var cur = root;

    while (cur != null || stack.Count > 0)
    {
        while (cur != null)
        {
            stack.Push(cur);
            cur = cur.left;
        }

        cur = stack.Pop();
        if (--k == 0) return cur.val;

        cur = cur.right;
    }

    return -1;
}
```

## Neden iteratif?
Recursion ile de yazılır ama burada erken çıkış ve bellek kontrolü için stack ile durmak iyi bir örnek.

## Karmaşıklık
- Zaman: O(h + k)
- Bellek: O(h)

## Tuzaklar
- `k`'yı 0 tabanlı saymak.
- Tüm ağacı gezip sonra sıralamak: O(n log n), gereksiz.

## Kendine sorular
- Sık sık `k` değeri değişiyorsa (ekleme/silme) hangi veri yapısı eklenir? (Cevap: her düğümde alt ağaç boyutu tutulan order-statistic tree; Gün 26-27'nin ötesi.)

## Tekrar
D+1, D+3, D+7.
