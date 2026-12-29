# 0007: Gözlemlenebilirlik: OpenTelemetry, Collector, Prometheus ve Grafana

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Tüm backend servisleri, `infra/` altındaki altyapı

## Bağlam

Servisler izlenmeden yapılan bir performans iddiası kanıtlanamaz. Ayrıca iş metriklerini (sipariş sayısı, ödeme sonuçları, saga süresi) görmek, teknik metriklerle birlikte sorunları erken yakalamayı sağlar.

## Karar

- Servisler OpenTelemetry .NET ile trace, metric ve log üretir (`AddSharedOpenTelemetry`). Metrikler ASP.NET Core, HttpClient ve Runtime enstrümantasyonunu ve `EticaretMicroservice.*` meter'larını içerir.
- Veriler OTLP gRPC ile **OpenTelemetry Collector**'a gönderilir.
- Collector, trace ve log'ları Aspire Dashboard'a, metrikleri ise Prometheus'un kazıyabileceği bir endpoint'e (`:8889`) iletir.
- **Prometheus** 15 saniyede bir metrikleri kazır. **Grafana**, Prometheus veri kaynağını ve "E-Ticaret İş Metrikleri" dashboard'unu dosya tabanlı provisioning ile yükler.

Sürümler sabitlenmiştir: Collector contrib 0.149.0, Prometheus v3.5.0, Grafana 12.0.0.

## Sonuçlar

**Artılar**
- Uygulama kodu yalnızca OTLP'ye konuşur; arka uç değiştiğinde servis kodu değişmez.
- İş metrikleri (`orders_created_total`, `payments_processed_total`, `order_saga_duration_seconds`) dashboard'da doğrudan görülebilir.

**Eksiler**
- Sayaçlar ve histogramlar `increase`/`rate` ile yorumlandığı için en az iki örnek gerekir; tek örnekte paneller 0 veya boş görünür.
- Collector'ın 8889 portu host'a açıktır; yalnızca Prometheus'un erişmesi gerekiyorsa kapatılabilir (açık nokta).
- Grafana'nın varsayılan yönetici şifresi (`admin`) yalnızca yerel geliştirme için kabul edilebilir; dış ortamda değiştirilmelidir.
- Ek üç konteyner (Collector, Prometheus, Grafana) yerel ortamın kaynak tüketimini artırır.

## İlgili kayıtlar

- Yok.
