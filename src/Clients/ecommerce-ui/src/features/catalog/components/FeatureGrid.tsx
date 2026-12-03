import { Box, Clock, Ruler, Sparkles } from "lucide-react";
import styles from "./FeatureGrid.module.css";

const FEATURES = [
  { icon: Box, title: "Malzeme", text: "Filament, parçanın kullanım yerine göre seçilir." },
  { icon: Ruler, title: "Boyut", text: "Küçük masa figüründen raf dekoruna farklı ölçüler." },
  { icon: Clock, title: "Baskı süresi", text: "Süre, parçanın boyutuna ve detayına göre değişir." },
  { icon: Sparkles, title: "Yüzey işlemi", text: "Doku ve bitiş, modele göre belirlenir." },
];

export default function FeatureGrid() {
  return (
    <div className={styles.grid}>
      {FEATURES.map(({ icon: Icon, title, text }) => (
        <div key={title} className={styles.feature}>
          <Icon size={28} className={styles.icon} aria-hidden="true" />
          <h3 className={styles.title}>{title}</h3>
          <p className={styles.text}>{text}</p>
        </div>
      ))}
    </div>
  );
}
