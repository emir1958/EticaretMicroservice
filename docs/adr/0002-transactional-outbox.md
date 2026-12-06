# 0002: Transactional outbox ve inbox (MassTransit + EF Core)

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Order, Stock ve Payment servisleri

## Bağlam

Bir servis veritabanına yazıp sonra mesaj yayınlarsa, yazma başarılı olup yayın başarısız olabilir ya da tersi olabilir. Her iki durumda da veri ile mesaj birbiriyle uyumsuz kalır: sipariş kaydedilmiş ama stok rezervasyonu hiç istenmemiştir.

## Karar

MassTransit'in EF Core outbox'ı kullanılır. Mesaj, iş verisiyle aynı veritabanı transaction'ı içinde outbox tablosuna yazılır; ayrı bir arka plan süreci bu tablodaki mesajları broker'a iletir. Tüketici tarafında inbox tablosu aynı mesajın ikinci kez işlenmesini engeller.

## Sonuçlar

**Artılar**
- Veri ile mesaj ya birlikte kalıcı olur ya da hiçbiri olmaz; "kaydedildi ama yayınlanmadı" durumu oluşmaz.
- Tüketici tarafında idempotency inbox ile sağlanır; yeniden teslimat güvenlidir.

**Eksiler**
- Teslimat en az bir kez garantisine dayanır. Tüketiciler yine de idempotent yazılmalıdır.
- Outbox tablosu ve iletim süreci ek yük ve izlenmesi gereken bir bileşen getirir.
- Mesajlar gecikmeli teslim edilebilir; kullanıcı arayüzündeki durum kısa süre eski kalabilir.

## İlgili kayıtlar

- [0001](0001-saga-orkestrasyonu.md): saga adımlarının mesajları bu mekanizmayla gönderilir.
