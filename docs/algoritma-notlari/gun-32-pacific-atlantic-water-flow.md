# Gün 32 — Pacific Atlantic Water Flow (LeetCode #417)

**Kalıp:** Multi-source BFS/DFS (kıyıdan içeri)

## Problem
Yükseklik matrisi. Su yüksekten alçağa akar. Hem Pasifik (üst/sol kenar) hem Atlantik (alt/sağ kenar) kenarına akabilen hücreleri dön.

## Yaklaşım
Her okyanus için ters düşün: kıyıdan başlayıp **yukarı doğru** (komşu yüksekliği ≥ mevcut) git. Ulaşılabilen hücreler o okyanusa akabilir. İki kümenin kesişimi cevaptır.

```csharp
public IList<IList<int>> PacificAtlantic(int[][] heights)
{
    int m = heights.Length, n = heights[0].Length;
    var pac = new bool[m, n];
    var atl = new bool[m, n];

    for (int r = 0; r < m; r++)
    {
        Flow(heights, pac, r, 0);
        Flow(heights, atl, r, n - 1);
    }
    for (int c = 0; c < n; c++)
    {
        Flow(heights, pac, 0, c);
        Flow(heights, atl, m - 1, c);
    }

    var result = new List<IList<int>>();
    for (int r = 0; r < m; r++)
        for (int c = 0; c < n; c++)
            if (pac[r, c] && atl[r, c])
                result.Add(new List<int> { r, c });

    return result;
}

private static void Flow(int[][] h, bool[,] visited, int r, int c)
{
    visited[r, c] = true;
    int[] dr = { 1, -1, 0, 0 };
    int[] dc = { 0, 0, 1, -1 };

    for (int d = 0; d < 4; d++)
    {
        int nr = r + dr[d], nc = c + dc[d];
        if (nr < 0 || nc < 0 || nr >= h.Length || nc >= h[0].Length) continue;
        if (visited[nr, nc]) continue;
        if (h[nr][nc] < h[r][c]) continue;

        Flow(h, visited, nr, nc);
    }
}
```

## Ters düşünmenin gücü
"Her hücreden okyanusa akar mı?" sorusu çok dallıdır. "Okyanustan hücreye çıkabilir miyim?" sorusu tek bir kıyıdan başlayan tek bir gezintidir.

## Karmaşıklık
- Zaman: O(m · n)
- Bellek: O(m · n)

## Tuzaklar
- Yönü tersine çevirmeyi unutmak: `h[nr][nc] < h[r][c]` ise geçme (akış yukarı çıkamaz).
- Kenar hücrelerini iki okyanus için de doğru başlatmak.

## Kendine sorular
- Recursion yerine BFS yazsan bellek nasıl değişir? (Cevap: queue, grid'e bağlı; yığın riski azalır.)

## Tekrar
D+1, D+3, D+7.
