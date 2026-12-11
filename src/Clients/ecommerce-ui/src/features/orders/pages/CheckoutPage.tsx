import { useEffect, useRef, useState, type SubmitEvent } from "react";
import { Link } from "react-router-dom";
import {
  ArrowLeft,
  CheckCircle,
  XCircle,
  Loader2,
  CreditCard,
  ShieldCheck,
  ShoppingBag,
  MapPin,
} from "lucide-react";
import { useCart } from "../../cart/CartContext";
import { useAuth } from "../../auth/AuthContext";
import { useCartStock } from "../../cart/useCartStock";
import { useOrderHub } from "../useOrderHub";
import { getErrorMessage, getErrorStatus } from "../../../lib/apiClient";
import { createOrder } from "../api";
import AddressForm from "../components/AddressForm";
import type { Address } from "../types";
import Alert from "../../../shared/components/Alert";
import Button, { ButtonLink } from "../../../shared/components/Button";
import EmptyState from "../../../shared/components/EmptyState";
import FormField from "../../../shared/components/FormField";
import Picture from "../../../shared/components/Picture";
import { formatPrice } from "../../../shared/utils/format";
import styles from "./CheckoutPage.module.css";

const EMPTY_ADDRESS: Address = {
  contactName: "",
  phone: "",
  city: "",
  district: "",
  street: "",
  zipCode: "",
  line: "",
};

const trimAddress = (address: Address): Address => ({
  contactName: address.contactName.trim(),
  phone: address.phone,
  city: address.city.trim(),
  district: address.district.trim(),
  street: address.street.trim(),
  zipCode: address.zipCode,
  line: address.line.trim(),
});

export default function CheckoutPage() {
  const { cart, totalAmount, setIsCartOpen } = useCart();
  const { hasStockIssue } = useCartStock();
  const { isAdmin } = useAuth();
  const { orderStatus, paymentPage } = useOrderHub();

  const [address, setAddress] = useState(EMPTY_ADDRESS);
  const [couponCode, setCouponCode] = useState("");

  const idempotencyKeyRef = useRef(crypto.randomUUID());
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [createdOrderId, setCreatedOrderId] = useState<number | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  // Kart bilgileri ödeme sağlayıcısının sayfasında girilir. Sepet burada temizlenmez: ödeme başarılı olursa backend
  // sepeti siler, başarısız olursa kullanıcı döndüğünde sepeti olduğu gibi bulur.
  const paymentPageUrl =
    createdOrderId !== null && paymentPage?.orderId === createdOrderId ? paymentPage.paymentPageUrl : null;

  useEffect(() => {
    if (paymentPageUrl) window.location.assign(paymentPageUrl);
  }, [paymentPageUrl]);

  // Admin hesabıyla sipariş verilemez (Order API de reddeder)
  if (isAdmin) {
    return (
      <EmptyState
        icon={ShieldCheck}
        title="Yönetici hesabı ile sipariş verilemez"
        text="Şu anda Admin yetkisine sahip bir hesapla oturum açtınız. Yönetici hesapları üzerinden sipariş oluşturulamaz."
        action={
          <div className={styles.resultActions}>
            <ButtonLink to="/admin/orders">Yönetici Paneline Git</ButtonLink>
            <ButtonLink to="/" variant="secondary">
              Mağazaya Dön
            </ButtonLink>
          </div>
        }
      />
    );
  }

  if (cart.length === 0 && !createdOrderId) {
    return (
      <EmptyState
        icon={ShoppingBag}
        title="Sepetiniz boş"
        text="Ödeme yapabilmek için sepetinize en az bir ürün eklemelisiniz."
        action={<ButtonLink to="/">Alışverişe Başla</ButtonLink>}
      />
    );
  }

  const handleCreateOrder = async (e: SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (cart.length === 0) return;

    setIsSubmitting(true);
    setErrorMessage(null);

    // Alıcı gönderilmez: backend kullanıcıyı token'dan alır, istemcinin beyanına güvenmez.
    try {
      const orderId = await createOrder(
        { address: trimAddress(address), items: cart, couponCode: couponCode.trim() },
        idempotencyKeyRef.current,
      );
      setCreatedOrderId(orderId);
    } catch (err) {
      console.error("Sipariş oluşturma hatası:", err);

      // Anahtar yalnızca sunucu isteği açıkça reddettiyse (4xx) yenilenir. Ağ hatasında (status yok) ve 5xx'te
      // sipariş oluşmuş olabilir: aynı anahtarla tekrar denemek ikinci sipariş yerine ilk cevabı döndürür.
      // 409: aynı anahtarla bir istek hâlâ işleniyor, anahtar yine korunur.
      const status = getErrorStatus(err);
      if (status !== undefined && status >= 400 && status < 500 && status !== 409) {
        idempotencyKeyRef.current = crypto.randomUUID();
      }

      setErrorMessage(getErrorMessage(err, "Sipariş oluşturulurken bir hata meydana geldi."));
      setIsSubmitting(false);
    }
  };

  // İptalden sonra formu (adres ve kart bilgileri durur) yeni bir istek olarak yeniden açar
  const retryOrder = () => {
    idempotencyKeyRef.current = crypto.randomUUID();
    setCreatedOrderId(null);
    setIsSubmitting(false);
    setErrorMessage(null);
  };

  // Sipariş verildi: SignalR'dan gelen canlı duruma göre sonuç ekranı
  if (createdOrderId) {
    const isLive = orderStatus && orderStatus.orderId === createdOrderId;
    const isCanceled = isLive && orderStatus.status === "Canceled";
    const isCompleted = isLive && !isCanceled;

    return (
      <div className={styles.result}>
        <div
          className={`${styles.resultIcon} ${
            isCompleted ? styles.iconSuccess : isCanceled ? styles.iconDanger : styles.iconPending
          }`}
        >
          {isCompleted ? <CheckCircle size={32} /> : isCanceled ? <XCircle size={32} /> : <Loader2 size={32} />}
        </div>
        <h1 className={styles.resultTitle}>
          {isCompleted ? "Siparişiniz onaylandı!" : isCanceled ? "Sipariş iptal edildi" : "Siparişiniz alındı"}
        </h1>
        <p className={styles.resultText}>
          {isCompleted
            ? "Stok ayrıldı ve ödemeniz başarıyla onaylandı."
            : isCanceled
              ? orderStatus.message || "Siparişiniz tamamlanamadı."
              : "Stok ayrılıyor, ardından güvenli ödeme sayfasına yönlendirileceksiniz."}
        </p>
        <span className={styles.orderNo}>Sipariş No #{createdOrderId}</span>
        <div className={styles.resultActions}>
          {isCanceled && <Button onClick={retryOrder}>Tekrar dene</Button>}
          <ButtonLink to={`/orders/${createdOrderId}`} variant={isCanceled ? "secondary" : "primary"}>
            Sipariş detayına git
          </ButtonLink>
          <ButtonLink to="/" variant="secondary">
            Alışverişe devam et
          </ButtonLink>
        </div>
      </div>
    );
  }

  return (
    <>
      <Link to="/" className={styles.back}>
        <ArrowLeft size={16} /> Mağazaya dön
      </Link>
      <h1 className={styles.title}>Ödeme</h1>

      <form onSubmit={handleCreateOrder} className={styles.layout}>
        <div>
          <section className={styles.panel}>
            <h2 className={styles.panelTitle}>
              <span className={styles.step} aria-hidden="true">1</span>
              <MapPin size={20} aria-hidden="true" /> Teslimat adresi
            </h2>
            <AddressForm value={address} onChange={setAddress} />
          </section>

          <section className={styles.panel}>
            <h2 className={styles.panelTitle}>
              <span className={styles.step} aria-hidden="true">2</span>
              <CreditCard size={20} aria-hidden="true" /> Ödeme
            </h2>

            {errorMessage && <Alert className={styles.field}>{errorMessage}</Alert>}

            <p className={styles.field}>
              Kart bilgilerinizi bir sonraki adımda güvenli ödeme sayfasında gireceksiniz. Kart bilgileriniz
              sitemize gelmez ve saklanmaz.
            </p>
          </section>
        </div>

        <aside className={`${styles.panel} ${styles.summary}`}>
          <h2 className={styles.panelTitle}>
            <ShoppingBag size={20} aria-hidden="true" /> Sipariş özeti
          </h2>
          {cart.map((item) => (
            <div key={item.id} className={styles.summaryItem}>
              <Picture src={item.imageUrl} alt={item.name} width={52} className={styles.thumb} />
              <div className={styles.itemInfo}>
                <div className={styles.itemName}>{item.name}</div>
                <div className={styles.itemMeta}>
                  {item.quantity} × {formatPrice(item.price)}
                </div>
              </div>
              <span className={styles.itemTotal}>{formatPrice(item.price * item.quantity)}</span>
            </div>
          ))}

          <div className={styles.shippingRow}>
            <span>Kargo</span>
            <span>Ücretsiz</span>
          </div>
          <FormField
            className={styles.field}
            label="İndirim kodu"
            maxLength={50}
            value={couponCode}
            onChange={(e) => setCouponCode(e.target.value)}
            hint="İndirim, ödeme sayfasında düşülmüş tutar olarak görünür"
            autoComplete="off"
          />

          <div className={styles.totalRow}>
            <span>Ödenecek tutar</span>
            <span className={styles.totalAmount}>{formatPrice(totalAmount)}</span>
          </div>

          {hasStockIssue && (
            <Alert className={styles.field}>
              Sepetteki bazı ürünlerin adedi stoğu aşıyor.{" "}
              <button type="button" className={styles.linkButton} onClick={() => setIsCartOpen(true)}>
                Sepeti düzenle
              </button>
            </Alert>
          )}

          <Button type="submit" size="lg" fullWidth disabled={isSubmitting || cart.length === 0 || hasStockIssue}>
            <ShieldCheck size={18} />
            {isSubmitting ? "Sipariş işleniyor..." : "Ödemeye geç"}
          </Button>
          <p className={styles.secure}>
            <ShieldCheck size={14} /> Ödeme, sağlayıcının güvenli sayfasında alınır
          </p>
        </aside>
      </form>
    </>
  );
}
