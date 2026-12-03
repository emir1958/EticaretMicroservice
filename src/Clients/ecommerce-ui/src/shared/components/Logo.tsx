import { brand } from "../../config/brand";
import styles from "./Logo.module.css";

// Marka işareti: filamentle çizilen "e", vurgulu uç yeni basılan kısım.
export default function Logo() {
  const [strong, light] = brand.wordmark;

  return (
    <span className={styles.logo}>
      <svg className={styles.mark} viewBox="5 5 22 22" aria-hidden="true">
        <path className={styles.markLine} d="M8 16H24A8 8 0 1 0 16 24" />
        <path className={styles.markAccent} d="M16 24A8 8 0 0 0 21.66 21.66" />
      </svg>
      <span className={styles.name}>
        {strong}
        <span className={styles.nameLight}>{light}</span>
      </span>
    </span>
  );
}
