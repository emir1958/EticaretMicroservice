# Gün 29 — Number of Islands (LeetCode #200)

**Kalıp:** Grid üzerinde DFS/BFS (flood fill)

## Problem
`'1'` (kara) ve `'0'` (su) ile dolu 2D grid. Bitişik karalardan oluşan ada sayısını bul. Bitişiklik dört yön (yukarı, aşağı, sol, sağ).

## Yaklaşım
Grid'i gez. Bir `'1'` bulunca ada sayısını artır ve o adanın tüm karalarını DFS ile `'0'`'a çevirerek "ziyaret edildi" say.

```csharp
public int NumIslands(char[][] grid)
{
    int count = 0;

    for (int r = 0; r < grid.Length; r++)
    {
        for (int c = 0; c < grid[0].Length; c++)
        {
            if (grid[r][c] == '1')
            {
                count++;
                Sink(grid, r, c);
            }
        }
    }

    return count;
}

private static void Sink(char[][] grid, int r, int c)
{
    if (r < 0 || c < 0 || r >= grid.Length || c >= grid[0].Length) return;
    if (grid[r][c] != '1') return;

    grid[r][c] = '0';

    Sink(grid, r + 1, c);
    Sink(grid, r - 1, c);
    Sink(grid, r, c + 1);
    Sink(grid, r, c - 1);
}
```

## Neden grid'i değiştiriyoruz?
Ziyaret edilenleri ayrı bir `bool[,]` ile de takip edebilirsin. Girdi değiştirilemiyorsa bu yol kullanılır; mülakatta bunu sor.

## Karmaşıklık
- Zaman: O(m · n)
- Bellek: O(m · n) recursion yığını (en kötü durumda)

## Tuzaklar
- Sınır kontrolünü atlamak.
- Yönleri unutmak: dört yönü de ekle.

## Kendine sorular
- Recursion yerine BFS kullanırsan bellek nasıl değişir? (Cevap: queue ile kuyruk boyutu, grid genişliğine bağlı; yığın derinliği kaygısını azaltır.)

## Tekrar
D+1, D+3, D+7.
