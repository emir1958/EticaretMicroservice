import { useEffect, useRef, useState, type KeyboardEvent, type PointerEvent, type ReactNode } from "react";
import { Rotate3d } from "lucide-react";
import Picture from "../../../shared/components/Picture";
import styles from "./ProductMedia.module.css";

interface ProductMediaProps {
  imageUrl: string;
  spinFrames: string[];
  alt: string;
  // Boyutu ve görünümü (ör. tükendi grisi) sayfa belirler
  className?: string;
  // Görselin üstünde duran rozetler (ör. indirim)
  children?: ReactNode;
}

type LoadState = "loading" | "ready" | "failed";

// Galerideki sabit görünümler 360° karelerinden seçilir: tur boyunca çeyrek açılar
const ANGLES = [
  { label: "Yan", at: 1 / 4 },
  { label: "Arka", at: 1 / 2 },
  { label: "Diğer yan", at: 3 / 4 },
];

const SPIN = -1;

// Ürün detayının görsel alanı. 360° kareleri varsa sürüklenerek döndürülen görünüm ve açı galerisi,
// yoksa (ya da kareler yüklenemezse) yalnızca ana görsel gösterilir.
export default function ProductMedia({ imageUrl, spinFrames, alt, className, children }: ProductMediaProps) {
  const [loadState, setLoadState] = useState<LoadState>(spinFrames.length > 0 ? "loading" : "failed");
  // SPIN: döndürülebilir görünüm; diğer değerler gösterilen sabit karenin sırası
  const [view, setView] = useState(SPIN);

  // Kareler önceden yüklenir: sürüklerken boş kare görünmesin. Bu sırada ana görsel ekranda kalır.
  useEffect(() => {
    if (spinFrames.length === 0) return;
    let cancelled = false;
    const load = (src: string) =>
      new Promise<boolean>((resolve) => {
        const image = new Image();
        image.onload = () => resolve(true);
        image.onerror = () => resolve(false);
        image.src = src;
      });

    Promise.all(spinFrames.map(load)).then((results) => {
      if (!cancelled) setLoadState(results.every(Boolean) ? "ready" : "failed");
    });
    return () => {
      cancelled = true;
    };
  }, [spinFrames]);

  const rootClass = [styles.root, className].filter(Boolean).join(" ");

  if (loadState !== "ready") {
    return (
      <div className={rootClass}>
        <div className={styles.stage}>
          <Picture src={imageUrl} alt={alt} width={960} loading="eager" className={styles.fill} />
          {children}
        </div>
      </div>
    );
  }

  const angleViews = ANGLES.map((angle) => ({ ...angle, frame: Math.round(angle.at * spinFrames.length) }));

  return (
    <div className={rootClass}>
      <div className={styles.stage}>
        {view === SPIN ? (
          <SpinViewer frames={spinFrames} alt={alt} />
        ) : (
          <img className={styles.still} src={spinFrames[view]} alt={alt} />
        )}
        {children}
      </div>

      <div className={styles.thumbs} role="group" aria-label="Görünümler">
        <button type="button" className={styles.thumb} aria-pressed={view === SPIN} onClick={() => setView(SPIN)}>
          <img src={spinFrames[0]} alt="" />
          <span className={styles.thumbBadge}>
            <Rotate3d size={16} aria-hidden="true" />
            360°
          </span>
        </button>
        {angleViews.map((angle) => (
          <button
            key={angle.label}
            type="button"
            className={styles.thumb}
            aria-pressed={view === angle.frame}
            onClick={() => setView(angle.frame)}
          >
            <img src={spinFrames[angle.frame]} alt="" />
            <span className="visually-hidden">{angle.label}</span>
          </button>
        ))}
      </div>
    </div>
  );
}

const wrap = (value: number, length: number) => ((value % length) + length) % length;

function SpinViewer({ frames, alt }: { frames: string[]; alt: string }) {
  const [frame, setFrame] = useState(0);
  const [hasInteracted, setHasInteracted] = useState(false);
  const drag = useRef<{ x: number; frame: number } | null>(null);

  // Açılışta ürün bir tur kendiliğinden döner; kullanıcı dokunursa ya da hareket azaltma seçiliyse dönmez
  useEffect(() => {
    if (hasInteracted || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    let step = 0;
    const timer = window.setInterval(() => {
      step += 1;
      setFrame(step % frames.length);
      if (step >= frames.length) window.clearInterval(timer);
    }, 80);
    return () => window.clearInterval(timer);
  }, [hasInteracted, frames.length]);

  // Görselin tam genişliği kadar sürüklemek bir tur döndürür
  const handlePointerDown = (e: PointerEvent<HTMLDivElement>) => {
    e.currentTarget.setPointerCapture(e.pointerId);
    drag.current = { x: e.clientX, frame };
    setHasInteracted(true);
  };

  const handlePointerMove = (e: PointerEvent<HTMLDivElement>) => {
    if (!drag.current) return;
    const pxPerFrame = e.currentTarget.clientWidth / frames.length;
    const delta = Math.round((e.clientX - drag.current.x) / pxPerFrame);
    setFrame(wrap(drag.current.frame + delta, frames.length));
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLDivElement>) => {
    const step = e.key === "ArrowRight" ? 1 : e.key === "ArrowLeft" ? -1 : 0;
    if (!step) return;
    e.preventDefault();
    setHasInteracted(true);
    setFrame((current) => wrap(current + step, frames.length));
  };

  const degrees = Math.round((frame / frames.length) * 360);

  return (
    <div
      className={styles.spin}
      role="slider"
      tabIndex={0}
      aria-label={`${alt}, 360° görünüm. Döndürmek için sürükleyin ya da ok tuşlarını kullanın.`}
      aria-valuemin={0}
      aria-valuemax={360}
      aria-valuenow={degrees}
      aria-valuetext={`${degrees}°`}
      onPointerDown={handlePointerDown}
      onPointerMove={handlePointerMove}
      onPointerUp={() => (drag.current = null)}
      onPointerCancel={() => (drag.current = null)}
      onKeyDown={handleKeyDown}
    >
      <img src={frames[frame]} alt="" draggable={false} />
      {!hasInteracted && (
        <span className={styles.hint} aria-hidden="true">
          <Rotate3d size={16} />
          Döndürmek için sürükle
        </span>
      )}
    </div>
  );
}
