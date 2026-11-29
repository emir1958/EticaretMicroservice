import type { FulfillmentStatus, OrderHistoryType, PaymentStatus } from "./types";

export const PAYMENT_STATUS_LABEL: Record<PaymentStatus, string> = {
  Alinmadi: "Alınmadı",
  Alindi: "Alındı",
  Basarisiz: "Başarısız",
  IadeEdildi: "İade edildi",
};

export const HISTORY_VIEW: Record<OrderHistoryType, { label: string; tone: "positive" | "negative" | "neutral" }> = {
  SiparisAlindi: { label: "Sipariş alındı", tone: "neutral" },
  StokAyrildi: { label: "Stok ayrıldı", tone: "positive" },
  StokYetersiz: { label: "Stok yetersiz", tone: "negative" },
  OdemeAlindi: { label: "Ödeme alındı", tone: "positive" },
  OdemeBasarisiz: { label: "Ödeme başarısız", tone: "negative" },
  Tamamlandi: { label: "Sipariş tamamlandı", tone: "positive" },
  IptalEdildi: { label: "Sipariş iptal edildi", tone: "negative" },
  Hazirlaniyor: { label: "Sipariş hazırlanıyor", tone: "neutral" },
  KargoyaVerildi: { label: "Sipariş kargoya verildi", tone: "positive" },
  TeslimEdildi: { label: "Sipariş teslim edildi", tone: "positive" },
  IadeEdildi: { label: "Ödeme iade edildi", tone: "neutral" },
};

export type StatusTone = "pending" | "completed" | "canceled" | "fulfillment" | "unknown";

export interface StatusView {
  label: string;
  tone: StatusTone;
}

const STATUS_VIEW = {
  pending: { label: "Ödeme Bekleniyor", tone: "pending" },
  completed: { label: "Tamamlandı", tone: "completed" },
  canceled: { label: "İptal Edildi", tone: "canceled" },
  Hazirlaniyor: { label: "Hazırlanıyor", tone: "fulfillment" },
  Kargoda: { label: "Kargoda", tone: "fulfillment" },
  TeslimEdildi: { label: "Teslim edildi", tone: "completed" },
} satisfies Record<string, StatusView>;

// API ve SignalR durumları aynı rozetleri kullanır.
const STATUS_KEYS: Partial<Record<string, keyof typeof STATUS_VIEW>> = {
  Beklemede: "pending",
  Pending: "pending",
  Tamamlandı: "completed",
  Completed: "completed",
  IptalEdildi: "canceled",
  Canceled: "canceled",
  Preparing: "Hazirlaniyor",
  Shipped: "Kargoda",
  Delivered: "TeslimEdildi",
};

export function getOrderStatusView(
  status: string | null | undefined,
  fulfillmentStatus?: FulfillmentStatus,
): StatusView {
  if (status === "Tamamlandı" && fulfillmentStatus && fulfillmentStatus !== "Baslamadi") {
    return STATUS_VIEW[fulfillmentStatus] ?? STATUS_VIEW.completed;
  }
  const key = status && Object.hasOwn(STATUS_KEYS, status) ? STATUS_KEYS[status] : undefined;
  return key ? STATUS_VIEW[key] : { label: status || "Bilinmiyor", tone: "unknown" };
}
