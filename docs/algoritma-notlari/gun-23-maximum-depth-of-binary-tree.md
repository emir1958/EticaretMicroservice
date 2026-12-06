# Gün 23 — Maximum Depth of Binary Tree (LeetCode #104)

**Kalıp:** DFS (recursion ile yükseklik)

## Problem
Kökten en uzak yaprağa olan en uzun yolun düğüm sayısı.

## Yaklaşım
Bir düğümün derinliği = `1 + max(sol derinlik, sağ derinlik)`. `null` için derinlik `0`.

```csharp
public int MaxDepth(TreeNode root)
{
    if (root == null) return 0;

    return 1 + Math.Max(MaxDepth(root.left), MaxDepth(root.right));
}
```

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(h)

## Tuzaklar
- Taban durumu `null` olmalı, `root.val` gibi bir şey değil.
- Derinliği kenar sayısı ile düğüm sayısı karıştırmak: soru düğüm sayısını ister.

## Kendine sorular
- Aynı çözüm BFS ile nasıl yazılır? (Cevap: seviye seviye gezip seviye sayısını say; Gün 24'e bağlanır.)

## Tekrar
D+1, D+3, D+7.
