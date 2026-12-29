# Gün 30 — Clone Graph (LeetCode #133)

**Kalıp:** Graph gezinti + eski→yeni eşleme (HashMap)

## Problem
Bağlantılı bir graph'ın derin kopyasını (deep copy) dön. Her düğüm yeni bir düğüm olmalı ve komşuluklar korunmalı.

LeetCode'da `Node` sınıfı: `val` ve `neighbors` listesi.

## Yaklaşım
DFS ile gez. Bir düğümü ilk kez görürsen kopyasını oluştur ve sözlüğe koy. Komşuları recursion ile kopyala. Döngüleri sözlük sayesinde sonsuz döngüye girmeden çözersin.

```csharp
public Node CloneGraph(Node node)
{
    if (node == null) return null;

    var map = new Dictionary<Node, Node>();
    return Clone(node, map);
}

private static Node Clone(Node node, Dictionary<Node, Node> map)
{
    if (map.TryGetValue(node, out var copy)) return copy;

    copy = new Node(node.val);
    map[node] = copy;

    foreach (var nb in node.neighbors)
        copy.neighbors.Add(Clone(nb, map));

    return copy;
}
```

## Neden `map[node] = copy` önce?
Kopyayı oluşturup sözlüğe koymadan komşulara inersen, döngüde aynı düğüm tekrar oluşturulur. Önce kaydet, sonra komşuları işle.

## Karmaşıklık
- Zaman: O(V + E)
- Bellek: O(V)

## Tuzaklar
- Sözlüğe eklemeyi komşulardan sonra yapmak: sonsuz recursion.
- `Node`'un eşitlik/hash davranışı: referans eşitliği istiyorsan varsayılan çalışır. Değer eşitliği tanımlarsan sorunlar çıkar.

## Kendine sorular
- BFS ile aynı çözüm nasıl olur? (Cevap: queue ile gez, aynı sözlüğü kullan.)

## Tekrar
D+1, D+3, D+7.
