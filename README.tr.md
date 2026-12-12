# E-Ticaret Mikroservisleri

[![CI](https://github.com/emir1958/EticaretMicroservice/actions/workflows/ci.yml/badge.svg)](https://github.com/emir1958/EticaretMicroservice/actions/workflows/ci.yml)

**Canlı demo:** https://frontend.proudsky-3908b795.northeurope.azurecontainerapps.io (ödemeler simüle edilir)

[English](README.md) | **Türkçe**

.NET 10 mikroservisleriyle geliştirilmiş, React + TypeScript mağaza ve yönetim paneline sahip bir e-ticaret platformu.
Projenin merkezinde sipariş akışı var: Order, Stock ve Payment servisleri arasında dağıtık bir işlem. Bu işlemi bir
saga yönetiyor ve transactional outbox deseni tutarlı tutuyor; zaman aşımı, geç gelen ödeme ve otomatik iade de buna dahil.

## Mimari

```mermaid
flowchart LR
    UI["React + TypeScript<br/>mağaza ve yönetim paneli"] -->|HTTPS + JWT| GW["API Gateway<br/>YARP · rate limiting"]
    UI <-.->|SignalR<br/>canlı sipariş durumu| ORD

    GW --> ID["Identity<br/>JWT üretir"]
    GW --> CAT["Catalog"]
    GW --> BAS["Basket"]
    GW --> ORD["Order<br/>saga orkestratörü"]
    GW --> STK["Stock"]

    ORD -->|HTTP + Polly<br/>fiyat doğrulama| CAT

    ORD <--> MQ{{"RabbitMQ<br/>MassTransit"}}
    STK <--> MQ
    PAY["Payment"] <--> MQ
    CAT <-->|ProductCreated / StockChanged| MQ

    ID --- SQL1[("SQL Server")]
    ORD --- SQL2[("SQL Server")]
    STK --- SQL3[("SQL Server")]
    PAY --- SQL4[("SQL Server")]
    CAT --- MDB[("MongoDB")]
    BAS --- RDS[("Redis")]
```

| Servis | Sorumluluk | Veri |
|---|---|---|
| **Gateway** | Tek giriş noktası (YARP), rate limiting, CORS, sağlık paneli | — |
| **Identity** | Kayıt, giriş, RS256 JWT üretimi (rol tabanlı: `Admin`, `User`), refresh token cookie'si, JWKS | SQL Server |
| **Catalog** | Ürünler; ürün event'lerini yayınlar, Stock'un event'leriyle beslenen stok okuma kopyasını tutar | MongoDB |
| **Basket** | Kullanıcı sepeti (girişte misafir sepetiyle birleştirilir) | Redis |
| **Order** | Siparişler (Clean Architecture + CQRS), sipariş saga'sı, SignalR ile canlı durum | SQL Server |
| **Stock** | Stok seviyeleri ve rezervasyonlar | SQL Server |
| **Payment** | Değiştirilebilir sağlayıcıyla ödeme ve iade (iyzico'nun barındırdığı ödeme formu ya da yerel sahte sağlayıcı) | SQL Server |

Dışarıya API açan servisler JWT'yi kendileri doğrular, yani güvenlik yalnızca gateway'e bağlı değildir.
İmza (özel) anahtarı yalnızca Identity'dedir; diğer servisler token'ı Identity'nin JWKS uç noktasından aldıkları genel anahtarla
doğrular, bu yüzden ele geçirilen bir servis token üretemez.
Payment'ın dışarıya açık bir API'si yoktur; yalnızca bus'tan gelen mesajları işler.

## Sipariş akışı

```mermaid
stateDiagram-v2
    [*] --> AwaitingStock: OrderCreated
    AwaitingStock --> AwaitingPayment: StockReserved
    AwaitingStock --> Canceled: StockFailed
    AwaitingPayment --> Completed: PaymentCompleted
    AwaitingPayment --> Canceled: PaymentFailed
    AwaitingStock --> Canceled: ödeme zaman aşımı
    AwaitingPayment --> Canceled: ödeme zaman aşımı
    AwaitingStock --> Canceled: müşteri iptali
    AwaitingPayment --> Canceled: müşteri iptali
    Completed --> Canceled: müşteri iptali → iade
    Canceled --> Canceled: geç gelen PaymentCompleted → iade
```

1. İstemci sepeti bir `Idempotency-Key` ile gönderir. Order her fiyatı Catalog'dan yeniden doğrular; istemcinin gönderdiği fiyata asla güvenilmez.
2. Sipariş ve `OrderCreatedEvent` **tek bir transaction'da** yazılır (transactional outbox). Stock ürünleri rezerve eder, Payment kartı çeker.
3. Saga (MassTransit state machine) siparişi tamamlar ya da iptal eder ve müşteriyi SignalR ile bilgilendirir.
4. Ödeme zaman aşımı RabbitMQ'nun delayed exchange'i ile zamanlanır. Sipariş iptal edildikten **sonra** ödeme gelirse saga iade başlatır; iade siparişe kaydedilir ve müşteriye gösterilir.
5. Her adım siparişin geçmişine yazılır ve sipariş sayfasında zaman çizelgesi olarak gösterilir.
6. Admin ödenmiş siparişi **Hazırlanıyor → Kargoda → Teslim edildi** adımlarıyla ilerletir. Müşteri kargoya verilene kadar iptal edebilir: saga stoğu bırakır ve ödemeyi iade eder. İptal ile kargoya verme aynı anda gelirse siparişin row version'ı karar verir.

## Öne çıkan mühendislik kararları

**Güvenilirlik ve tutarlılık**
- **Saga orkestrasyonu:** her durum/event çifti için açık bir karar var; kopya ve sıra dışı gelen event'ler de dahil (ör. ödemenin stok sonucundan önce gelmesi).
- **Transactional outbox ve inbox** (MassTransit + EF Core): Order, Stock ve Payment'ta mesaj kaybı ya da tekrarı yok, "kaydedildi ama yayınlanmadı" durumu oluşmuyor.
- **Her seviyede idempotency:** sipariş oluşturmada `Idempotency-Key` filtresi, idempotent consumer'lar, `UPDLOCK` ile korunan iade.
- **Eşzamanlılık:**
  - Saga pessimistic satır kilidi kullanıyor; daha önceki optimistic yapı eşzamanlı event'lerde SQL deadlock'una yol açıyordu.
  - Stok tek bir koşullu `UPDATE` ile rezerve ediliyor, bu yüzden asla eksiye düşmüyor.
- **Zaman aşımı için emniyet ağı:** zamanlanmış mesajı kaybolan zaman aşımlarını arka plandaki bir sweeper yeniden tetikliyor.
- **Dayanıklılık:** Order → Catalog HTTP çağrısında Polly (standard resilience handler); bus'ta retry ve dead-letter kuyrukları.

**Kimlik doğrulama**
- Kısa ömürlü access token (15 dk, RS256) yalnızca tarayıcı belleğinde durur. Oturumu, `HttpOnly; SameSite=Strict` cookie'deki
  (yol: `/api/auth`) **refresh token** sürdürür. Farklı `aud` taşıyan imzalı bir JWT'dir (access token olarak kullanılamaz) ve
  kullanıcının `TokenVersion` değerini taşır; çıkışta bu sürüm artar ve token başına bir şey saklamadan kullanıcının tüm refresh
  token'ları geçersiz olur. Takas: cihaz bazında çıkış ve yeniden kullanım (replay) tespiti yok.
- Gateway'de hız sınırları kullanıcı / IP başınadır.

**Domain ve API tasarımı**
- Order servisi **Clean Architecture** (Domain / Application / Infrastructure / WebApi), **MediatR ile CQRS** ve **FluentValidation** kullanıyor.
- Zengin domain modeli: durum değişiklikleri aggregate metotlarından geçiyor ve bu metotlar geçmiş kaydını da ekliyor. Durum ile geçmiş birbirinden ayrışamıyor.
- Validation veritabanı kısıtlarını birebir yansıtıyor; geçersiz girdi SQL'de `500` ile patlamak yerine `400` dönüyor.
- Mağaza kataloğu tarayıcıda değil, **MongoDB'de sayfalanıyor, filtreleniyor ve sıralanıyor** (`GET /api/products/search`). Arama, Türkçe harfleri sadeleştirilmiş bir `SearchText` alanında escape edilmiş regex ile yapılıyor: `isik` yazınca `Işık` bulunuyor, kullanıcı girdisi regex olarak yorumlanamıyor.

**Frontend (React 19 + TypeScript, strict)**
- Feature tabanlı yapı ve belgelenmiş bağımlılık kuralları ([ARCHITECTURE.md](src/Clients/ecommerce-ui/ARCHITECTURE.md)).
- Tiplendirilmiş API katmanı, race condition'a karşı güvenli bir `useAsync` hook'u, misafir/kullanıcı sepeti birleştirme, stoğu hesaba katan sepet, SignalR ile canlı sipariş durumu.

**Test ve teslimat**
- Birim testleri ve **Testcontainers ile gerçek SQL Server** üzerinde çalışan entegrasyon testleri: saga geçişleri, zaman aşımları, eşzamanlılık, iadeler.
- **GitHub Actions** CI backend ve frontend job'larını çalıştırıyor ve backend servislerin imajlarını derliyor; `master`'da imajlar GHCR'a gönderiliyor (`ghcr.io/emir1958/eticaret-*:latest`). `master` korumalı ve yeşil kontrol olmadan değişiklik kabul etmiyor.
- **Gözlemlenebilirlik:** OpenTelemetry trace ve log'ları Aspire dashboard'da izlenebiliyor.

## Teknolojiler

| Alan | Teknolojiler |
|---|---|
| Backend | .NET 10, ASP.NET Core, EF Core 10, MassTransit 8, MediatR, FluentValidation, SignalR, YARP |
| Veri ve mesajlaşma | SQL Server, MongoDB, Redis, RabbitMQ (delayed message exchange) |
| Frontend | React 19, TypeScript, Vite, React Router, CSS Modules |
| Test | xUnit, FluentAssertions, Moq, Testcontainers, MassTransit test harness |
| DevOps | Docker Compose, GitHub Actions, OpenTelemetry, Aspire dashboard |

## Lokal çalıştırma

**Gereksinimler:** Docker, Node.js 24 (frontend için), .NET 10 SDK (yalnızca testleri çalıştırmak için).

```bash
# 1. Yapılandırma: şablonu kopyalayıp şifreleri ve JWT anahtarını doldurun
cp .env.example .env

# 2. Backend: tüm servisler ve altyapı (veritabanları açılışta migrate edilir)
docker compose up -d --build

# 3. Frontend
cd src/Clients/ecommerce-ui
npm ci
npm run dev        # http://localhost:5173
```

| Adres | |
|---|---|
| http://localhost:5173 | Mağaza ve yönetim paneli (`/admin`; `ADMIN_SEED_EMAIL` / `ADMIN_SEED_PASSWORD` ile giriş) |
| http://localhost:5000 | API gateway |
| http://localhost:5000/health-dashboard | Servis sağlığı |
| http://localhost:18888 | Aspire dashboard (trace, log) |
| http://localhost:15672 | RabbitMQ yönetim paneli |

**Ödemeler:** `PAYMENT_PROVIDER=Fake` (varsayılan) ile ödeme adımında her zaman başarılı olan yerel bir test sayfası açılır.
`PAYMENT_PROVIDER=Iyzico` ve sandbox anahtarlarıyla (`Iyzico__ApiKey`, `Iyzico__SecretKey`) iyzico'nun barındırdığı forma yönlendirilir;
`5528790000000008` kartı başarılı olur, `4111111111111129` reddedilir.

**Örnek veri:** `.env` içinde `SEED_SAMPLE_DATA=true` verilirse servisler açılışta bir kez örnek ürün, müşteri ve son 60 güne
yayılmış sipariş ekler (mağaza ve raporlar boş görünmesin diye). Mevcut kayıtlara dokunulmaz. Örnek müşterilerin e-postaları
`@ornek.test` ile biter ve giriş yapamaz; örnek siparişler saga'dan geçmez. Yönetim panelindeki *Sistem durumu* sayfası
örnek ve gerçek kayıt sayılarını ayrı gösterir.

## Testler

```bash
dotnet test tests/EticaretMicroservice.UnitTests
dotnet test tests/EticaretMicroservice.IntegrationTests          # Order: saga, zaman aşımları, eşzamanlılık
dotnet test tests/EticaretMicroservice.Stock.IntegrationTests
dotnet test tests/EticaretMicroservice.Payment.IntegrationTests
dotnet test tests/EticaretMicroservice.Catalog.IntegrationTests  # Mongo: arama, filtre, sıralama, sayfalama
dotnet test tests/EticaretMicroservice.Basket.IntegrationTests   # Redis
```

Entegrasyon testleri SQL Server, MongoDB veya Redis'i bir container'da (Testcontainers) başlattığı için Docker'ın çalışıyor olması gerekir.

Tarayıcı smoke testi (Playwright, Chromium): `docker compose up -d` ile backend'leri başlatın, ardından `src/Clients/ecommerce-ui` içinde `npm run e2e` çalıştırın. Ana sayfa, ürün listesi ve detayı ile sepete ekleme akışını kontrol eder. CI bunu `e2e` job'ında çalıştırır.

### Yük testi (k6)

`loadtests/k6/catalog.js`, gateway'e (`localhost:5000`) arama ve ürün detayı isteklerini 60 saniye boyunca sabit hızda gönderir. Stack ayaktayken PowerShell'den çalıştırın:

```powershell
docker run --rm -e RATE=100 -v "C:\yol\EticaretMicroservices\loadtests\k6:/scripts" grafana/k6 run /scripts/catalog.js
```

Docker Desktop üzerinde yerel sonuçlar (bulut ölçümü değil): 100 istek/sn'de p95 9,3 ms, 0 başarısız istek; 400 istek/sn'de p95 9,4 ms, 0 başarısız istek. 400 istek/sn testinde verim tavanı bulunamadı. Test yalnızca katalog okumalarını kapsar; sipariş akışı henüz yük testinden geçmedi.

### Katalog önbelleği (HybridCache)

Arama, kategori ve ürün detayı okumaları `HybridCache` ile önbelleğe alınır (bellek L1 + Redis L2). `loadtests/k6/catalog-search.js`, 200 istek/sn, 60 saniye, 20.027 ürün, her senaryo 3 koşu, Docker Desktop üzerinde yerel:

| Senaryo | p95 1. / 2. / 3. koşu |
|---|---|
| Önbellek açık | 10,1 / 52,4 / 71,4 ms |
| Önbellek kapalı | 246 / 1190 / 1200 ms |

İki senaryoda da başarısız istek %0. Varyans yüksek (n=3). Tasarım ve ödünler: [ADR 0008](docs/adr/0008-katalog-onbellek.md).

## Bilinen sınırlar

Bunlar bilinçli olarak verilmiş ödünler; gizlenmek yerine belgelendi:
- **SignalR Redis backplane Order için yapılandırıldı** (`ConnectionStrings__Redis`). Redis paylaşan iki SignalR host'uyla doğrulandı (bir host'tan gönderilen mesaj diğer host'a bağlı istemciye ulaştı; Redis yokken ulaşmadı). Docker compose'ta iki Order konteyneriyle henüz doğrulanmadı.
- **Katalog araması koleksiyonu tarıyor.** Alt dize regex'i index kullanamıyor; demo katalog için yeterli, büyük katalogda Atlas Search veya Elasticsearch gerekir. Stok durumu, Stock'un `StockChangedEvent`'iyle beslenen bir okuma kopyası olarak Catalog'a ulaşır ve mağaza stokta olmayan ürünleri göstermez. Bu eventual consistency'dir: ürün tükendikten sonra kısa süre listede kalabilir (önbellek de yalnızca ürün stokta var/yok arasında geçiş yaptığında geçersiz kılınır), ödemede son söz yine Stock'tadır. Stok durumuna göre sıralama yapılmadı.
- **iyzico yalnızca sandbox'ta çalışıyor.** Alıcının TC kimlik numarası ve IP adresi sandbox için sabit değerler; aynı gün iptal ile iade sandbox'ta uçtan uca denendi. Tutar bazlı iade yedeği henüz denenmedi.

## Dokümantasyon

- [Frontend mimarisi](src/Clients/ecommerce-ui/ARCHITECTURE.md)
- [Order saga: deploy sırası ve riskler](docs/order-saga/step4-deploy-risks.md)
- [Order saga: hata kuyruğu runbook'u](docs/order-saga/error-queue-runbook.md)
- [Mimari karar kayıtları (ADR)](docs/adr/README.md)
