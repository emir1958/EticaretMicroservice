# 0006: Kimlik doğrulama: kısa ömürlü access token ve HttpOnly refresh cookie

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Identity servisi, Gateway, React istemcisi

## Bağlam

Tarayıcıda çalışan bir istemcinin oturumu hem güvenli hem de kullanıcı için kesintisiz olmalıdır. Uzun ömürlü bir token tarayıcı depolamasında (`localStorage`) XSS ile çalınabilir. Her isteğe yeni token üretmek ise oturumun uzun sürmesini zorlaştırır.

## Karar

- **Access token** kısa ömürlüdür (15 dakika), RS256 ile imzalanır ve yalnızca tarayıcının bellek alanında tutulur.
- **Refresh token** `HttpOnly; SameSite=Strict` bir cookie'de, yalnızca `/api/auth` yolunda gönderilir. Ayrı bir audience ile imzalanmış bir JWT'dir; access token olarak kullanılamaz.
- Refresh token, kullanıcının `TokenVersion` değerini taşır. Çıkış yapıldığında bu değer artırılır; böylece kullanıcının bütün refresh token'ları, token başına bir kayıt tutulmadan geçersiz olur.

Rate limit'ler Gateway'de kullanıcı ve IP bazında uygulanır.

## Sonuçlar

**Artılar**
- Access token XSS ile kalıcı olarak çalınamaz; refresh token JavaScript'ten okunamaz.
- Çıkış, kullanıcının tüm oturumlarını token başına depolama olmadan sonlandırır.

**Eksiler**
- Cihaz bazlı çıkış yoktur: bir cihazdan çıkış, kullanıcının tüm oturumlarını kapatır.
- Refresh token tekrar kullanım tespiti (replay detection) yapılmaz.
- `SameSite=Strict` ve yol kısıtı, cookie'nin yalnızca belirli isteklerde gönderilmesi anlamına gelir; bu nedenle istemci yapısı ve API yolları birbirine bağlıdır.

## İlgili kayıtlar

- Yok.
