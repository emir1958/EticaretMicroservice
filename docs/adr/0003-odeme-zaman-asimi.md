# 0003: Ödeme zaman aşımı: RabbitMQ delayed exchange ve yedek tarayıcı

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Order servisi, RabbitMQ altyapısı

## Bağlam

Müşteri siparişi verdikten sonra belirli bir süre içinde ödeme yapmazsa sipariş iptal edilmelidir. Bu gecikmeli bir olaydır ve süre dolmadan önce uygulama yeniden başlayabilir.

Bir arka plan işçisi (`OrderTimeoutWorker`) ile süreleri periyodik olarak taramak ilk çözümdü. Bu yaklaşım zamanlamayı veritabanı taramasına bağlar ve tarama aralığı kadar gecikme getirir. Sonrasında bu işçi kaldırıldı.

## Karar

Zaman aşımı, RabbitMQ'nun delayed message exchange plugin'i ile zamanlanmış bir mesaj olarak gönderilir (`UseDelayedMessageScheduler()`). Plugin, RabbitMQ image'ına `infra/rabbitmq/Dockerfile` ile sabitlenmiş bir sürümle eklenir ve SHA-256 ile doğrulanır.

Zamanlanmış mesaj bir nedenle kaybolursa diye yedek bir `OrderTimeoutSweeper` arka plan servisi vardır; süresi dolmuş ama zaman aşımı tetiklenmemiş siparişleri yeniden tetikler.

Ödeme gecikip zaman aşımından sonra gelirse, saga iade komutu gönderir (bkz. [0004](0004-iade-stratejisi.md)).

## Sonuçlar

**Artılar**
- Zamanlama broker'da yapılır; tarama aralığına bağlı gecikme yoktur.
- Yedek tarayıcı, zamanlanmış mesaj kaybolsa bile siparişin sonsuza kadar bekleyip kalmasını engeller.

**Eksiler**
- Plugin, RabbitMQ image'ının özel bir yapılandırmasını gerektirir. Plugin olmadan zamanlanmış mesaj teslim edilmez ve siparişler `Beklemede` kalır. Bu, `docs/order-saga/step4-deploy-risks.md` içinde deploy riski olarak belgelenmiştir.
- Plugin'in gecikmiş mesajları tek node'da tuttuğu ve iptal edilemediği bilinmektedir. Saga bu nedenle iptal edilemeyen mesajları token kontrolü (`PaymentTimeoutTokenId`) ve terminal durumlardaki `Ignore` ile etkisiz kılar.
- Yedek tarayıcı ek bir arka plan servisi ve tekrar eden sorgu demektir.

## İlgili kayıtlar

- [0001](0001-saga-orkestrasyonu.md)
- [0004](0004-iade-stratejisi.md)
