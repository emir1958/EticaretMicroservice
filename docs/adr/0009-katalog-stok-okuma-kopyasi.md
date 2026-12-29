# 0009: Katalogda stok okuma kopyası (sürümlü StockChangedEvent)

- **Durum:** Kabul edildi (2026-12-12)
- **Kapsam:** Stock ve Catalog servisleri

## Bağlam

Stoğun sahibi Stock servisidir (SQL Server); ürünler ve arama ise Catalog'dadır (MongoDB). Mağaza listesinin stokta olmayan ürünü göstermemesi istendi. Bu, sayfalı ve filtreli bir sorgunun içinde "stokta var mı" bilgisini gerektirir.

Değerlendirilen seçenekler:

- **Catalog her aramada Stock'u çağırır (senkron HTTP):** Her liste isteği Stock'a bağımlı olur, Stock yavaşlarsa ya da düşerse arama da düşer. Sayfalama için önce tüm ürünlerin stoğu sorgulanmalıdır.
- **Filtreyi istemcide yapmak:** Sayfa 12 ürünle geldikten sonra elenen ürünler sayfayı eksik bırakır, toplam adet ve sayfa sayısı yanlış çıkar.
- **Catalog'da okuma kopyası (seçilen):** Stock, stok değiştikçe olay yayınlar; Catalog bunu kendi belgesine yazar ve filtreyi Mongo'da çalıştırır.

## Karar

- Stock, müsait stok değiştiğinde `StockChangedEvent { ProductId, AvailableStock, Version }` yayınlar: rezervasyon, iade (ödeme başarısız ya da sipariş iptali), yeni stok kaydı ve admin stok güncellemesinde. Kesinleştirme (`Confirm`) müsait stoğu değiştirmediği için olay üretmez. Çok kalemli siparişte bir kalem yetmez ve önceki kalemler geri alınırsa net değişiklik olmadığından olay yayınlanmaz.
- Olay, stok güncellemesiyle aynı transaction'da outbox'a yazılır ([0002](0002-transactional-outbox.md)): stok değişip olay kaybolmaz, olay çıkıp stok değişmemiş olmaz. Değer olarak fark değil, son mutlak değer taşınır.
- `ProductStock.Version` her stok güncellemesinde aynı `UPDATE` içinde artar. Mesajlar sırasız işlenebilir (outbox sırası commit sırasıyla aynı olmayabilir, consumer eşzamanlı çalışır); Catalog yalnızca mevcut değerden **daha yeni** sürümü uygular, eski ya da aynı sürüm sessizce atlanır.
- Catalog, ürün belgesine `AvailableStock` ve `StockVersion` alanlarını yazar (API'de gösterilmez). Mağaza aramasının ve kategori sayımının filtresi her zaman `AvailableStock > 0`'dır. Stok olayı hiç gelmemiş ürün de elenir: stok kaydı olmayan ürün zaten satın alınamaz.
- Admin ekranları `GET /api/products` (tam liste) kullanmaya devam eder; ürün detayı doğrudan bağlantıyla stokta olmasa da açılır.
- Ürün güncellemesi `ReplaceOne` yerine `$set` kullanır ve stok alanlarını dışarıda bırakır; aksi halde okunduktan sonra gelen bir stok olayı eski değerle ezilirdi.
- Önbellek ([0008](0008-katalog-onbellek.md)) her stok olayında değil, yalnızca ürünün görünürlüğü (stokta var/yok) değiştiğinde geçersiz kılınır. Sipariş akışında stok sürekli değişir; her olayda tüm önbelleği boşaltmak önbelleği anlamsız kılardı.
- Geçiş ve onarım için admin korumalı `POST /api/stocks/republish` tüm stokları yeniden yayınlar. Aynı sürüm tekrar gelirse Catalog yok sayar, bu yüzden çağrı tekrarlanabilir.

## Sonuçlar

**Artılar**
- Liste sorgusu Stock'a bağlı değildir; filtre, sayfalama ve toplam adet tek Mongo sorgusunda doğru çıkar.
- Sıra bağımsızlık: eski mesaj yeni değeri ezmez. Test: "eski sürüm yok sayılır".
- Stock'un yazma yolu (transaction, outbox) değişmedi; yalnızca olay eklendi.

**Eksiler**
- **Eventual consistency:** Ürün tükendikten sonra kısa süre listede kalabilir, ya da stok eklenince geç görünür. Ödemede son söz Stock'tadır (rezervasyon `UPDATE ... WHERE AvailableStock >= n`), yani yanlış gösterim fazla satışa yol açmaz, yalnızca kullanıcıya geç bir hata gösterir.
- **Dağıtım sırası:** Catalog yeni sürümle açıldığında, `republish` çalışana kadar vitrin boş görünür (hiçbir üründe stok olayı yoktur). Sıra: Stock (migration) → Catalog → `republish`.
- Yeni ürün, Stock kaydı oluşturup olayı yayınlayana kadar vitrinde görünmez.
- Stok bilgisi iki yerde tutulur (Stock'ta asıl, Catalog'da kopya). Kopya bozulursa `republish` ile onarılır, ancak sürüm eşitse (aynı durum) Catalog üzerine yazmaz.
- `republish` tüm satırları tek transaction'da outbox'a yazar; çok büyük stok tablosunda parçalanması gerekir.
- Vitrin yalnızca filtreler; "stokta olanları öne al" gibi sıralama yapılmadı.

## İlgili kayıtlar

- [0002](0002-transactional-outbox.md): olayın stok güncellemesiyle birlikte kalıcı olması.
- [0005](0005-katalog-mongodb-arama.md): filtrenin eklendiği arama sorgusu.
- [0008](0008-katalog-onbellek.md): görünürlük değişince geçersiz kılma.
