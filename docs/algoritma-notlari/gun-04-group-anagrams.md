# Gün 4 — Group Anagrams (LeetCode #49)

**Kalıp:** Ortak anahtar ile gruplama (HashMap)

## Problem
String dizisini anagram olanlar aynı grupta olacak şekilde grupla.

## Yaklaşım
Anagramların ortak bir **anahtarı** vardır: harfleri sıralanmış hali. `"eat"`, `"tea"`, `"ate"` → `"aet"`. Bu anahtarı `Dictionary<string, List<string>>` anahtarı yap.

```csharp
public IList<IList<string>> GroupAnagrams(string[] strs)
{
    var groups = new Dictionary<string, List<string>>();

    foreach (var s in strs)
    {
        var chars = s.ToCharArray();
        Array.Sort(chars);
        var key = new string(chars);

        if (!groups.TryGetValue(key, out var list))
        {
            list = new List<string>();
            groups[key] = list;
        }

        list.Add(s);
    }

    return groups.Values.Cast<IList<string>>().ToList();
}
```

## Alternatif anahtar — O(n·k)
Sıralama yerine 26 elemanlı sayaç dizisinden bir anahtar üret (`"1#0#0#...#1"` gibi). Sıralama maliyetinden kurtulursun.

## Karmaşıklık
- Sıralı anahtar: Zaman O(n · k log k), n = string sayısı, k = en uzun string uzunluğu
- Bellek: O(n · k)

## Tuzaklar
- `List<string>`i sözlüğe eklemeyi unutmak. Bu kodda liste yeni oluşturulunca hemen sözlüğe konur, bu yüzden `list.Add` doğru yerde.
- `IList` dönüşümü için LeetCode'un imzası gereği `Cast` kullanılır.

## Kendine sorular
- Anahtar olarak neden `char[]` değil de `string` kullandık? (Cevap: `char[]` referans tipidir, sözlük eşitliği içeriği karşılaştırmaz.)

## Tekrar
D+1, D+3, D+7.
