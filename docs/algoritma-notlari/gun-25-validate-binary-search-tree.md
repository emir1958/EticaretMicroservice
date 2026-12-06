# Gün 25 — Validate Binary Search Tree (LeetCode #98)

**Kalıp:** Recursion + aralık (min/max) kısıtı

## Problem
Ağaç geçerli bir BST mi? Her düğüm, sol alt ağacındaki tüm değerlerden büyük ve sağ alt ağacındaki tüm değerlerden küçük olmalı.

## Yaygın hata
Sadece `node.left.val < node.val` gibi yerel kontrol yetmez. Torun bile kök aralığını bozabilir.

## Yaklaşım
Her düğüm için izin verilen bir aralık `(min, max)` taşı. Sola giderken `max`'ı düğümün değeriyle, sağa giderken `min`'i düğümün değeriyle güncelle.

```csharp
public bool IsValidBST(TreeNode root) => Validate(root, long.MinValue, long.MaxValue);

private static bool Validate(TreeNode node, long min, long max)
{
    if (node == null) return true;

    if (node.val <= min || node.val >= max) return false;

    return Validate(node.left, min, node.val)
        && Validate(node.right, node.val, max);
}
```

## Neden `long`?
Sınırları `int.MinValue` / `int.MaxValue` ile tutarsak, değer tam bu sınırdaysa yanlış sonuç verir. `long` bu taşmayı önler.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(h)

## Alternatif
Inorder traversal yapıp değerlerin artan sırada olduğunu kontrol et (Gün 27'deki inorder mantığı).

## Kendine sorular
- Inorder yaklaşımı neden geçerli? (Cevap: BST'nin inorder çıktısı sıralıdır; sıralı değilse BST değildir.)

## Tekrar
D+1, D+3, D+7.
