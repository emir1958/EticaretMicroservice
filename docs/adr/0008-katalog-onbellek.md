# 0008: Katalog önbelleği: HybridCache (bellek + Redis)

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Catalog servisi

## Bağlam

Vitrin okumaları (arama, kategori, ürün detayı) sık tekrar eder, buna karşın sonuçlar yavaş değişir. Her okumada MongoDB'ye gitmek gereksiz yük üretir. Arama sorgusu regex taraması yaptığı için bu maliyet ürün sayısıyla birlikte artar.

Catalog birden fazla instance'ta çalışabilir. Bu nedenle önbelleğin yalnızca tek bir sürecin belleğinde durması, instance'lar arasında tutarsız cevaplara yol açar.

## Karar

- Okumalar `IProductService`'i saran bir decorator olan `CachedProductService` üzerinden `HybridCache` ile önbelleğe alınır. Mongo'ya erişim `ProductService`'te kalır; decorator yalnızca okumalar için araya girer.
- `HybridCache` iki katmanlıdır: L1 bellekte (1 dakika), L2 Redis'te (5 dakika). Redis, instance'lar arasında ortak ikinci katmandır.
- Yazmalar (create, update, delete) sonrasında tüm katalog girdileri tek bir etiketle (`catalog`) geçersiz kılınır. Ürün sayısı küçük ve yazmalar seyrek olduğu için ürün bazlı seçici geçersiz kılma yapılmaz.
- Admin listesi (`GetAllAsync`) önbelleğe alınmaz; sayfalama olmayan tam liste admin ekranına aittir ve kod bu okumayı doğrudan Mongo'dan yapar.
- Paket: `Microsoft.Extensions.Caching.Hybrid` 10.1.0 (.NET 10 ile çalışır; 10.0.x serisinde bu paketin o sürümü NuGet'te bulunmadığı için 10.1.0 seçildi).

## Sonuçlar

**Artılar**
- Sıcak sorgularda Mongo'ya giden istek sayısı düşer; ölçüm aşağıda.
- Redis sayesinde bir instance'ın yazdığı geçersiz kılma diğer instance'larda da geçerli olur (L2 üzerinden).
- Decorator sayesinde `ProductService` ve Mongo kodu değişmez; önbellek kapatılabilir ya da test edilebilir.

**Eksiler**
- Geçersiz kılma kaba taneli (tüm katalog). Yazma sıklığı artarsa her yazma tüm önbelleği boşaltır; o zaman ürün bazlı etiket düşünülmelidir.
- Okumalar en fazla 5 dakika eski olabilir. Fiyat veya stok gibi anlık değerlerin bu tazelikte gösterilmesi kabul edilmiştir.
- Redis bir bağımlılıktır. Redis'in davranışı (erişilemez olduğunda L1'e düşme) bu ADR'de doğrulanmadı; yük altında ayrıca test edilmelidir.
- Önbellek anahtarı sorgu nesnesinin JSON serileştirilmiş hâlinden üretilir (`search:{json}`).

## Ölçüm

Yerel compose, 20.027 ürün, `loadtests/k6/catalog-search.js`, 200 istek/sn, 60 saniye, her senaryo 3 kez. Hata oranı iki senaryoda da %0.

| Senaryo | p95 (1. / 2. / 3. koşu) |
|---|---|
| Önbellek açık | 10,1 / 52,4 / 71,4 ms |
| Önbellek kapalı | 246 / 1190 / 1200 ms |

Sonuçlar Docker Desktop üzerinde alındı; bulut ölçümü değildir ve koşular arası varyans yüksektir (n=3). Redis'te önbellek anahtarları ve isabetler doğrulandı.

## İlgili kayıtlar

- [0007](0007-gozlemlenebilirlik.md): ölçümlerin Prometheus/Grafana üzerinden izlenmesi.
- [0005](0005-katalog-mongodb-arama.md): önbelleğin koruduğu arama sorgusunun kaynağı.
