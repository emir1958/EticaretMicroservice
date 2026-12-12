# Mimari Karar Kayıtları (ADR)

Bu klasör projenin önemli mimari kararlarını kayıt altına alır. Her karar tek bir dosyadadır; bir karar değiştiğinde eski kayıt silinmez, durumu "Yerine geçti" olarak işaretlenir ve yenisi eklenir.

| No | Karar | Durum |
|---|---|---|
| [0001](0001-saga-orkestrasyonu.md) | Sipariş akışı için MassTransit saga orkestrasyonu | Kabul edildi |
| [0002](0002-transactional-outbox.md) | Transactional outbox ve inbox (MassTransit + EF Core) | Kabul edildi |
| [0003](0003-odeme-zaman-asimi.md) | Ödeme zaman aşımı: RabbitMQ delayed exchange ve yedek tarayıcı | Kabul edildi |
| [0004](0004-iade-stratejisi.md) | İade: önce iyzico Cancel, olmazsa tutar bazlı Refund | Kabul edildi |
| [0005](0005-katalog-mongodb-arama.md) | Katalog: MongoDB üzerinde sunucu tarafı arama | Kabul edildi |
| [0006](0006-kimlik-dogrulama.md) | Kimlik doğrulama: kısa ömürlü access token ve HttpOnly refresh cookie | Kabul edildi |
| [0007](0007-gozlemlenebilirlik.md) | Gözlemlenebilirlik: OpenTelemetry, Collector, Prometheus ve Grafana | Kabul edildi |
| [0008](0008-katalog-onbellek.md) | Katalog önbelleği: HybridCache (bellek + Redis) | Kabul edildi |
| [0009](0009-katalog-stok-okuma-kopyasi.md) | Katalogda stok okuma kopyası (sürümlü StockChangedEvent) | Kabul edildi |

Kayıtlar, kararların kodda uygulandığı tarihe göre değil, dokümantasyon tarihi olan 2026-12-06 itibarıyla yazıldı. Kararların ilk alındığı tarihler commit geçmişinde aranmalıdır.
