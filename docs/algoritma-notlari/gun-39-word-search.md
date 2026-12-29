# Gün 39 — Word Search (LeetCode #79)

**Kalıp:** Grid backtracking (ziyaret işaretli DFS)

## Problem
Harf gridinde kelimeyi bitişik hücrelerden (dört yön) oluşturabilir miyiz? Aynı hücre bir yolda iki kez kullanılamaz.

## Yaklaşım
Her hücreden başla. `word[k]` ile eşleşiyorsa, hücreyi geçici olarak işaretle, dört yöne recursion yap, sonra işareti **geri al**.

```csharp
public bool Exist(char[][] board, string word)
{
    for (int r = 0; r < board.Length; r++)
        for (int c = 0; c < board[0].Length; c++)
            if (Dfs(board, word, r, c, 0)) return true;

    return false;
}

private static bool Dfs(char[][] board, string word, int r, int c, int k)
{
    if (k == word.Length) return true;
    if (r < 0 || c < 0 || r >= board.Length || c >= board[0].Length) return false;
    if (board[r][c] != word[k]) return false;

    char saved = board[r][c];
    board[r][c] = '#';

    bool found = Dfs(board, word, r + 1, c, k + 1)
              || Dfs(board, word, r - 1, c, k + 1)
              || Dfs(board, word, r, c + 1, k + 1)
              || Dfs(board, word, r, c - 1, k + 1);

    board[r][c] = saved;
    return found;
}
```

## Neden geri alıyoruz?
Aynı hücre başka bir yolda kullanılabilir. İşareti kalıcı bırakırsan başka başlangıç noktaları yanlış sonuç verir.

## Karmaşıklık
- Zaman: O(m · n · 4^L), L = kelime uzunluğu
- Bellek: O(L) recursion

## Tuzaklar
- Geri almayı unutmak.
- `k == word.Length` kontrolünü sınır kontrolünden önce yapmamak: sıra önemli değil ama `k == word.Length` yaparsan biten kelimeyi doğru yakalarsın.

## Kendine sorular
- Kelime listesi için aranırsa hangi veri yapısını eklersin? (Cevap: Trie, Gün 42 sonrası konusu.)

## Tekrar
D+1, D+3, D+7.
