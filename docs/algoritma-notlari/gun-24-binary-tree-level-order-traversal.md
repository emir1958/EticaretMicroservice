# Gün 24 — Binary Tree Level Order Traversal (LeetCode #102)

**Kalıp:** BFS (Queue ile seviye seviye)

## Problem
Ağacın değerlerini seviye seviye, her seviye ayrı liste olacak şekilde dön.

## Yaklaşım
Queue'ya kökü koy. Her turda o anki kuyruk uzunluğu kadar düğüm çek; bu bir seviyedir. Çocukları kuyruğa ekle.

```csharp
public IList<IList<int>> LevelOrder(TreeNode root)
{
    var result = new List<IList<int>>();
    if (root == null) return result;

    var queue = new Queue<TreeNode>();
    queue.Enqueue(root);

    while (queue.Count > 0)
    {
        int levelSize = queue.Count;
        var level = new List<int>();

        for (int i = 0; i < levelSize; i++)
        {
            var node = queue.Dequeue();
            level.Add(node.val);

            if (node.left != null) queue.Enqueue(node.left);
            if (node.right != null) queue.Enqueue(node.right);
        }

        result.Add(level);
    }

    return result;
}
```

## Neden `levelSize` sabit?
Döngü içinde kuyruk değişir. Seviye boyutunu başta alıp sadece o kadar düğüm çekmek seviye ayrımını sağlar.

## Karmaşıklık
- Zaman: O(n)
- Bellek: O(w), w ağacın en geniş seviyesi

## Tuzaklar
- `levelSize`'ı döngü koşuluna yazmak: her iterasyonda değişir.
- Boş kök için erken dönüş yapmamak.

## Kendine sorular
- BFS ile DFS hangisi bellekte daha az yer kaplar, neden? (Cevap: geniş ağaçlarda BFS daha çok; derin ağaçlarda DFS daha çok. Bu yüzden ikisini bilmek lazım.)

## Tekrar
D+1, D+3, D+7.
