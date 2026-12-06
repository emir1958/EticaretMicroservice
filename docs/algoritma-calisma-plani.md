# Algoritma Çalışma Planı (6 Hafta, Günde 15-20 dk)

## Kurallar

- Her gün **1 yeni problem** çöz (20 dk süre koy).
- Önce yaklaşımı yaz: brute force → optimize. Big-O'yu belirt.
- 20 dk'da çözemezsen çözümü oku, kapat, kendi cümlenle yeniden anlat.
- Her yeni problemi **tekrar listesine** ekle. Tekrar zamanları: **D+1, D+3, D+7**.
- Hafta sonu (7. gün) o haftanın en zor problemini sesli anlatarak çöz.
- Dil: C#. Sık kullanılan yapılar: `Dictionary`, `HashSet`, `Stack<T>`, `Queue<T>`, `PriorityQueue<TElement, TPriority>`.

## Hafta 1: Arrays & Hashing, Two Pointers

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | Two Sum (1) | HashMap ile tamamlayıcı arama |
| 2 | Contains Duplicate (217) | HashSet |
| 3 | Valid Anagram (242) | Frekans sayımı |
| 4 | Group Anagrams (49) | Sıralanmış anahtar ile gruplama |
| 5 | Top K Frequent Elements (347) | Frekans + sıralama/heap |
| 6 | Valid Palindrome (125) | Two Pointers |
| 7 | Two Sum II (167) | Sıralı dizide Two Pointers |

## Hafta 2: Two Pointers, Sliding Window, Stack

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | 3Sum (15) | Sıralama + Two Pointers |
| 2 | Container With Most Water (11) | Two Pointers |
| 3 | Best Time to Buy and Sell Stock (121) | Tek geçiş, min takibi |
| 4 | Longest Substring Without Repeating Characters (3) | Sliding Window |
| 5 | Product of Array Except Self (238) | Prefix / suffix çarpımı |
| 6 | Valid Parentheses (20) | Stack |
| 7 | Min Stack (155) | Yardımcı stack ile O(1) min |

## Hafta 3: Stack, Binary Search, Linked List

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | Daily Temperatures (739) | Monotonic stack |
| 2 | Evaluate Reverse Polish Notation (150) | Stack |
| 3 | Binary Search (704) | Binary Search |
| 4 | Search in Rotated Sorted Array (33) | Binary Search varyasyonu |
| 5 | Koko Eating Bananas (875) | Binary Search on answer |
| 6 | Reverse Linked List (206) | Pointer manipülasyonu |
| 7 | Merge Two Sorted Lists (21) | İki pointer ile birleştirme |

## Hafta 4: Trees, Linked List

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | Invert Binary Tree (226) | Recursion |
| 2 | Maximum Depth of Binary Tree (104) | DFS |
| 3 | Binary Tree Level Order Traversal (102) | BFS + Queue |
| 4 | Validate Binary Search Tree (98) | Aralık kontrolü |
| 5 | Lowest Common Ancestor of a BST (235) | BST özelliği |
| 6 | Kth Smallest Element in a BST (230) | Inorder traversal |
| 7 | Linked List Cycle (141) | Fast & slow pointers |

## Hafta 5: Graphs, Heap

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | Number of Islands (200) | DFS/BFS grid |
| 2 | Clone Graph (133) | Graph traversal + Dictionary |
| 3 | Course Schedule (207) | Topological sort / cycle |
| 4 | Pacific Atlantic Water Flow (417) | Multi-source BFS/DFS |
| 5 | Last Stone Weight (1046) | Max heap (`PriorityQueue`) |
| 6 | Kth Largest Element in a Stream (703) | Min heap, boyut k |
| 7 | K Closest Points to Origin (973) | Heap |

## Hafta 6: Backtracking, Dynamic Programming

| Gün | Yeni problem | Kalıp |
|---|---|---|
| 1 | Subsets (78) | Backtracking |
| 2 | Permutations (46) | Backtracking |
| 3 | Combination Sum (39) | Backtracking + budama |
| 4 | Word Search (79) | Grid backtracking |
| 5 | Climbing Stairs (70) | DP (1D) |
| 6 | House Robber (198) | DP (1D) |
| 7 | Coin Change (322) | DP, minimum sayı |

## Sonrası

- Hafta 7 ve sonrası: Tüm tekrar listesini D+7 zamanlamasıyla dön.
- Mock mülakat: Haftada 1 kez, bir Medium problemi 30 dk'da sesli anlat.
- Önceki haftalardaki zor problemleri tekrar et.

## Kalıp Kartları (Hızlı Notlar)

**HashMap / HashSet:** Tekrar kontrolü ve "daha önce gördüm mü" sorularında O(1) arama sağlar. Tuzak: boş girdi ve tek eleman durumlarını unutmak.

**Two Pointers:** Sıralı dizi veya iki yönden ilerleme gerektiğinde kullan. Tuzak: sıralama gerekip gerekmediğini kontrol etmemek.

**Sliding Window:** "Ardışık alt dizi/alt string" sorularında kullan. Sol ve sağ pointer, pencere durumu bir `HashSet`/`Dictionary` ile tutulur. Tuzak: pencereyi küçültme koşulunu yanlış kurmak.

**Stack:** Eşleştirme (parantez) ve "bir sonraki büyük/küçük eleman" sorularında kullan. Monotonic stack, sürekli artan/azalan sıra tutar.

**Binary Search:** Sadece sıralı veri için değil, "cevap uzayında" arama için de kullanılabilir (Koko örneği). Tuzak: sonsuz döngü ve `mid` hesaplama hataları. `mid = l + (r - l) / 2` kullan.

**Linked List:** Fast/slow pointer döngü tespitinde, pointer manipülasyonunda. Tuzak: `null` kontrolünü atlamak.

**Tree (DFS/BFS):** DFS recursion ile yazılır, BFS için `Queue<T>` kullanılır. Tuzak: `null` root ve tek düğümlü ağaç.

**Graph:** Grid'ler de bir graph'tır. DFS/BFS için ziyaret edilenleri takip et. Topological sort, bağımlılık sorularında (Course Schedule) kullan.

**Heap:** "k-en büyük/küçük" ve sürekli min/max gereken yerlerde. C#'ta `PriorityQueue` varsayılan olarak min heap'tir; max heap için önceliği negatifleyerek veya karşılaştırıcıyla çevir.

**Backtracking:** Tüm olasılıkları üret, geçersiz dalları erken kes (budama). Şablon: seçim → recursion → geri alma.

**DP:** Alt problemlerin tekrarını saklayarak zamanı azalt. Önce recursion + memo ile çöz, sonra tabloya çevir. Tuzak: başlangıç değerlerini yanlış tanımlamak.

## Takip Tablosu

- [ ] Hafta 1 tamamlandı
- [ ] Hafta 2 tamamlandı
- [ ] Hafta 3 tamamlandı
- [ ] Hafta 4 tamamlandı
- [ ] Hafta 5 tamamlandı
- [ ] Hafta 6 tamamlandı

## Tekrar Listesi Şablonu

| Tarih | Problem | Kalıp | Hata/Takılma | D+1 | D+3 | D+7 |
|---|---|---|---|---|---|---|
|  |  |  |  | [ ] | [ ] | [ ] |
