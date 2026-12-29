# Gün 31 — Course Schedule (LeetCode #207)

**Kalıp:** Topological sort (Kahn algoritması) veya döngü tespiti

## Problem
`numCourses` ders ve `[a, b]` ön koşulları (b'yi bitirmeden a alınamaz). Tüm dersleri alabilir miyiz? Yani graph'ta döngü yok mu?

## Yaklaşım (Kahn)
- Her dersin **giriş derecesini** (kendisine bağımlı olan ön koşul sayısı) hesapla.
- Giriş derecesi 0 olanları kuyruğa koy.
- Kuyruktan çek, o dersin bağımlı olduğu derslerin derecesini azalt. Sıfıra düşenleri kuyruğa ekle.
- Sonunda işlenen ders sayısı `numCourses`'a eşitse döngü yok.

```csharp
public bool CanFinish(int numCourses, int[][] prerequisites)
{
    var adj = new List<int>[numCourses];
    for (int i = 0; i < numCourses; i++) adj[i] = new List<int>();

    var indegree = new int[numCourses];
    foreach (var p in prerequisites)
    {
        adj[p[1]].Add(p[0]);
        indegree[p[0]]++;
    }

    var queue = new Queue<int>();
    for (int i = 0; i < numCourses; i++)
        if (indegree[i] == 0) queue.Enqueue(i);

    int taken = 0;
    while (queue.Count > 0)
    {
        int course = queue.Dequeue();
        taken++;

        foreach (var next in adj[course])
        {
            indegree[next]--;
            if (indegree[next] == 0) queue.Enqueue(next);
        }
    }

    return taken == numCourses;
}
```

## Karmaşıklık
- Zaman: O(V + E)
- Bellek: O(V + E)

## Tuzaklar
- Kenar yönünü ters kurmak: `[a, b]` için `b → a` kenarı.
- Döngü varsa `taken < numCourses` olur; bunu `true` sanmak.

## Kendine sorular
- Ders sırasını da döndürmek istesen (Course Schedule II) ne değişir? (Cevap: işlenen dersleri bir listeye eklersin, bu topological sıradır.)

## Tekrar
D+1, D+3, D+7.
