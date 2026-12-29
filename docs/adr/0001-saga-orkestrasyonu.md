# 0001: Sipariş akışı için MassTransit saga orkestrasyonu

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Order servisi

## Bağlam

Bir sipariş birden fazla serviste işlenir: stok ayırma (Stock), ödeme (Payment) ve sipariş durumu (Order). Her adımın başarısız olabileceği ve geç gelebileceği bir ortamda bu adımların tutarlı bir sonuca varması gerekir. Mesajlar arası sıra garanti edilmez; ödeme sonucu stok sonucundan önce gelebilir.

Alternatif olarak adımların birbirini doğrudan tetiklediği bir choreography düşünüldü. Bu yapıda akışın tamamı tek bir yerde okunamaz ve bir adımın eksik kalması fark edilmez.

## Karar

Sipariş akışı, MassTransit'in `OrderStateMachine` saga'sıyla orkestre edilir. Saga her durum-olay çifti için açık bir karar verir, tekrar eden ve sırası bozuk olayları da kapsar. Saga durumu SQL Server'da tutulur ve satır kilidiyle (pessimistic lock) güncellenir.

## Sonuçlar

**Artılar**
- Akış tek bir yerden okunabilir; durum geçişleri açıkça tanımlıdır.
- Geç veya tekrar eden olaylar için davranış tanımlıdır ve testle doğrulanır (saga entegrasyon testleri).

**Eksiler**
- Saga, Order servisinde tek bir merkezi bileşen olur; akış mantığı bu servise bağlanır.
- İlk denemede optimistic concurrency kullanıldı ve eşzamanlı olaylarda SQL deadlock'ları oluştu. Pessimistic lock'a geçildi. Bu, yüksek eşzamanlılıkta satır kilidi süresini artırır.

## İlgili kayıtlar

- [0002](0002-transactional-outbox.md): saga'nın yayınladığı mesajların kaybolmaması için.
- [0003](0003-odeme-zaman-asimi.md): saga içindeki zaman aşımı mekanizması.
