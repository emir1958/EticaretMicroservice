# 0004: İade: önce iyzico Cancel, olmazsa tutar bazlı Refund

- **Durum:** Kabul edildi (kayıt tarihi 2026-12-06)
- **Kapsam:** Payment servisi, `IyzicoPaymentService`

## Bağlam

Sipariş iptal edildiğinde veya ödeme geç geldiğinde (zaman aşımından sonra) ödenen tutar iade edilmelidir. iyzico iki farklı iade API'si sunar:

- **Cancel:** Ödemenin tamamını geri alır, ancak yalnızca gün sonu mutabakatından önce geçerlidir.
- **Refund (tutar bazlı):** Belirli bir tutarı geri öder; daha geç tarihlerde de çalışır.

## Karar

`RefundPaymentAsync` önce Cancel'ı dener. Cancel başarısız olursa tutar bazlı Refund çağrılır. Sağlayıcı ödenenden fazlasını iade etmediği için aynı para iki kez geri dönmez. İade işlemi `RefundPaymentCommandConsumer` içinde `UPDLOCK` ile korunur; aynı iade iki kez çalışmaz.

## Sonuçlar

**Artılar**
- Aynı gün iptaller tam ve tek işlemle geri alınır.
- Gün sonu sonrasında da iade yapılabilir.

**Eksiler**
- Hangi yolun çalıştığı log'da ayrıca belirtilmez. Doğrulama için iyzico panelindeki işlem tipine bakmak gerekir.
- Tutar bazlı yol sandbox'ta henüz test edilmemiştir; yalnızca aynı gün Cancel yolu uçtan uca doğrulanmıştır.
- Sandbox dışında gerçek bir ödeme ile test yapılmamıştır.

## İlgili kayıtlar

- [0003](0003-odeme-zaman-asimi.md): zaman aşımından sonra gelen ödemelerin iadesi bu karara dayanır.
