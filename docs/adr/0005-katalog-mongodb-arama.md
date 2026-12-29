# 0005: Katalog: MongoDB üzerinde sunucu tarafı arama

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Catalog servisi

## Bağlam

Vitrin ürün listesi büyüdükçe tüm ürünleri istemciye çekip tarayıcıda filtrelemek ve sıralamak yavaşlar ve veri israfına yol açar. Arama, filtre ve sayfalama işlemlerinin bir yerde yapılması gerekir.

Catalog servisi verisini MongoDB'de tutar. Bu, ürün belgelerinin alanlarının sık değişmesi ve katalog tarafında ilişkisel bir bütünlük ihtiyacının olmaması nedeniyle seçildi.

## Karar

Arama, filtreleme, sıralama ve sayfalama MongoDB'de yapılır (`GET /api/products/search`). Türkçe karakterler (ör. `ı`, `ş`) aranabilirlik için normalize edilmiş bir `SearchText` alanında tutulur, böylece `isik` araması `Işık` ürününü bulur. Kullanıcı girdisi regex'e verilmeden önce kaçış karakterlerinden arındırılır; böylece girdi bir regex desenine dönüşemez. İndeksler `CatalogIndexInitializer` ile oluşturulur ve mevcut veriler için geriye dönük doldurma yapılır.

## Sonuçlar

**Artılar**
- Veri ihtiyacı kadar çekilir; istemci büyük listeleri taşımaz.
- Regex enjeksiyonu engellenir; arama Türkçe karakterlerde beklenen sonucu verir.

**Eksiler**
- Regex araması tam metin araması kadar verimli değildir; büyük veri setlerinde metin indeksi gerekebilir.
- Stokta olan ürünlere göre filtre sunucu tarafında yapılmaz. Bu özellik, stok okuma modeli eklenene kadar geri alınmıştır (backlog: 1.3b).
- İki veri deposu (SQL Server ve MongoDB) bulunduğu için tutarlılık servis sınırında yönetilmelidir.

## İlgili kayıtlar

- Yok.
