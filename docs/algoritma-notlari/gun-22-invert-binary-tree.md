# Gün 22 — Invert Binary Tree (LeetCode #226)

**Kalıp:** Recursion (ağaç üzerinde DFS)

## Problem
Ağacı ayna görüntüsüne çevir: her düğümün sol ve sağ çocuklarını yer değiştir.

## Yaklaşım
Kök için: önce sol alt ağacı, sonra sağ alt ağacı tersine çevir, sonra ikisini yer değiştir. Temel durum: `null` düğüm.

```csharp
public TreeNode InvertTree(TreeNode root)
{
    if (root == null) return null;

    var left = InvertTree(root.left);
    var right = InvertTree(root.right);

    root.left = right;
    root.right = left;

    return root;
}
```

## Karmaşıklık
- Zaman: O(n) — her düğüm bir kez ziyaret
- Bellek: O(h) — çağrı yığını, h ağaç yüksekliği

## Tuzaklar
- `root.left = right` yazıp `left`'i kaybetmek: önce ikisini ayrı değişkenlerde tut veya sırayla swap yap.
- `null` kontrolünü unutmak.

## Kendine sorular
- İteratif (stack/queue) ile yapılabilir mi? (Cevap: evet, BFS/DFS ile düğümleri gezip swap yaparsın.)

## Tekrar
D+1, D+3, D+7.
