import { useEffect, useState } from "react";
import * as signalR from "@microsoft/signalr";
import { env } from "../../config/env";
import { getValidAccessToken } from "../../lib/session";

export interface OrderStateMessage {
  orderId: number;
  status: "Completed" | "Canceled" | "Preparing" | "Shipped" | "Delivered";
  message: string;
}

export interface PaymentPageMessage {
  orderId: number;
  paymentPageUrl: string;
}

// Bileşen bağlantı kurulurken unmount olursa (StrictMode, sayfa değişimi) start() bu hatalarla iptal edilir
function isExpectedStopError(err: unknown) {
  return err instanceof Error && (err.name === "AbortError" || err.message.includes("negotiation"));
}

export function useOrderHub() {
  const [orderStatus, setOrderStatus] = useState<OrderStateMessage | null>(null);
  const [paymentPage, setPaymentPage] = useState<PaymentPageMessage | null>(null);

  useEffect(() => {
    let isMounted = true;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(env.orderHubUrl, {
        // Bağlanırken ve yeniden bağlanırken çağrılır; token süresi dolmaya yakınsa önce yenilenir
        accessTokenFactory: async () => (await getValidAccessToken()) ?? "",
      })
      .withAutomaticReconnect()
      // Kütüphanenin kendi logları kapalı: bağlantı hataları aşağıda start() içinde ele alınır.
      // Aksi halde StrictMode'un açılırken kapattığı bağlantı bile konsola hata olarak düşer.
      .configureLogging(signalR.LogLevel.None)
      .build();

    connection.on("ReceiveOrderState", (message: OrderStateMessage) => {
      if (isMounted) setOrderStatus(message);
    });

    connection.on("ReceivePaymentPage", (message: PaymentPageMessage) => {
      if (isMounted) setPaymentPage(message);
    });

    connection.onreconnected(() => {
      connection.invoke("JoinOrderGroup").catch((err: unknown) => {
        console.error("Yeniden bağlandıktan sonra gruba katılınamadı:", err);
      });
    });

    const start = async () => {
      try {
        await connection.start();
        if (isMounted) await connection.invoke("JoinOrderGroup");
      } catch (err) {
        if (!isExpectedStopError(err)) console.error("SignalR bağlantı hatası:", err);
      }
    };

    start();

    return () => {
      isMounted = false;
      connection.off("ReceiveOrderState");
      connection.off("ReceivePaymentPage");
      connection.stop().catch(() => {});
    };
  }, []);

  return { orderStatus, paymentPage };
}
