import { Link } from "react-router-dom";
import { ArrowRight } from "lucide-react";
import { brand } from "../../../config/brand";
import { useAsync } from "../../../shared/hooks/useAsync";
import Alert from "../../../shared/components/Alert";
import Button, { ButtonLink } from "../../../shared/components/Button";
import Picture from "../../../shared/components/Picture";
import Skeleton from "../../../shared/components/Skeleton";
import { formatPrice } from "../../../shared/utils/format";
import { getProductsWithStock } from "../api";
import { categoryOf, discountPercent, listCategories, sortProducts, UNCATEGORIZED } from "../catalogView";
import ProductGrid from "../components/ProductGrid";
import styles from "./HomePage.module.css";

const PROMISES = ["Ücretsiz kargo", "Stok senin için ayrılır", "Canlı sipariş takibi", "Güvenli ödeme"];

const HERO_IMAGE = "/home/hero.png";
const STORY_IMAGE = "/home/story.png";
const SCENES = [
  {
    title: "Masa dekoru",
    text: "Çalışırken göz önünde duran küçük parçalar.",
    image: "/home/scene-spider.png",
  },
  {
    title: "Hediye",
    text: "Birine özel, raflarda kolay bulunmayan seçenekler.",
    image: "/home/scene-hulk.png",
  },
  {
    title: "Koleksiyon",
    text: "Yan yana dizildikçe tamamlanan figürler.",
    image: "/home/scene-ghost.png",
  },
];

const categoryLink = (name: string) => `/products?category=${encodeURIComponent(name)}`;

export default function HomePage() {
  const { data: products = [], error, isLoading, reload } = useAsync(getProductsWithStock, []);

  const featured = sortProducts(products, "featured");
  const inStock = featured.filter((p) => p.availableStock > 0);
  const withImage = inStock.filter((p) => p.imageUrl);
  // Ürün azken ikinci sahne aynı ürünleri tekrar gösterir
  const spotlights = withImage.slice(0, withImage.length > 6 ? 2 : 1);
  const onSale = inStock.filter((p) => discountPercent(p) !== null);
  const categories = listCategories(products).filter((c) => c.name !== UNCATEGORIZED);
  const sceneLink = (title: string) =>
    categories.some((c) => c.name === title) ? categoryLink(title) : "/products";

  return (
    <>
      <section className={`full-bleed ${styles.hero}`}>
        <Picture src={HERO_IMAGE} alt="" width={1920} loading="eager" className={styles.heroMedia} />
        <div className={styles.heroText}>
          <span className={styles.eyebrow}>{brand.tagline}</span>
          <h1 className={styles.heroTitle}>Küçük parçalar, sana ait köşeler</h1>
          <ButtonLink to="/products" size="lg">
            Koleksiyonu keşfet
          </ButtonLink>
        </div>
      </section>

      {error && (
        <Alert className={styles.error}>
          Ürünler şu anda yüklenemiyor.{" "}
          <Button variant="ghost" size="sm" onClick={reload}>
            Tekrar dene
          </Button>
        </Alert>
      )}

      {isLoading && <Skeleton className={`full-bleed ${styles.spotlightSkeleton}`} />}

      {spotlights.map((product) => (
        <section key={product.id} className={`full-bleed ${styles.spotlight}`}>
          <Link to={`/product/${product.id}`} className={styles.spotlightLink} tabIndex={-1} aria-hidden="true">
            <Picture src={product.imageUrl} alt="" width={960} className={styles.spotlightMedia} />
          </Link>
          <div className={styles.spotlightText}>
            <span className={styles.eyebrow}>{categoryOf(product)}</span>
            <h2 className={styles.spotlightName}>{product.name}</h2>
            <p className={styles.spotlightDescription}>{product.description}</p>
            <span className={styles.spotlightPrice}>{formatPrice(product.price)}</span>
            <ButtonLink to={`/product/${product.id}`} variant="secondary">
              Ürünü incele
            </ButtonLink>
          </div>
        </section>
      ))}

      {categories.length > 0 && (
        <section className={styles.section}>
          <div className={styles.sectionHead}>
            <h2 className={styles.sectionTitle}>Kategoriler</h2>
            <Link to="/products" className={styles.sectionLink}>
              Tüm ürünler <ArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
          <div className={`full-bleed ${styles.categories}`}>
            {categories.map((category) => (
              <Link key={category.name} to={categoryLink(category.name)} className={styles.tile}>
                <Picture src={category.imageUrl} alt="" width={720} className={styles.categoryPicture} />
                <span className={styles.tileLabel}>
                  <span className={styles.tileText}>{category.count} ürün</span>
                  <span className={styles.tileTitle}>{category.name}</span>
                </span>
              </Link>
            ))}
          </div>
        </section>
      )}

      {!error && (
        <section className={styles.section}>
          <div className={styles.sectionHead}>
            <h2 className={styles.sectionTitle}>Öne çıkanlar</h2>
            <Link to="/products" className={styles.sectionLink}>
              Koleksiyonun tamamı <ArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
          <ProductGrid products={inStock.slice(0, 8)} isLoading={isLoading} columns="wide" />
        </section>
      )}

      {onSale.length > 1 && (
        <section className={styles.section}>
          <div className={styles.sectionHead}>
            <h2 className={styles.sectionTitle}>İndirimdekiler</h2>
            <Link to="/products?sale=1" className={styles.sectionLink}>
              Tüm indirimler <ArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
          <ProductGrid products={sortProducts(onSale, "discount").slice(0, 4)} columns="wide" />
        </section>
      )}
      <section className={styles.section}>
        <div className={styles.sectionHead}>
          <h2 className={styles.sectionTitle}>Nerede duracak?</h2>
        </div>
        <div className={`full-bleed ${styles.scenes}`}>
          {SCENES.map((scene) => (
            <Link key={scene.title} to={sceneLink(scene.title)} className={styles.tile}>
              <Picture src={scene.image} alt="" width={720} className={styles.scenePicture} />
              <span className={styles.tileLabel}>
                <span className={styles.tileTitle}>{scene.title}</span>
                <span className={styles.tileText}>{scene.text}</span>
              </span>
            </Link>
          ))}
        </div>
      </section>

      <section className={`full-bleed ${styles.story}`}>
        <Picture src={STORY_IMAGE} alt="" width={1920} className={styles.storyMedia} />
        <div className={styles.storyText}>
          <span className={styles.eyebrow}>Atölyeden</span>
          <h2 className={styles.storyTitle}>Katman katman şekillenir</h2>
          <p className={styles.storyBody}>
            Her parça dijital bir modelle başlar, yazıcıda ince katmanlar halinde yükselir ve gideceği köşeye hazırlanır.
          </p>
          <ButtonLink to="/products" variant="secondary" size="lg">
            Koleksiyonu gör
          </ButtonLink>
        </div>
      </section>

      <ul className={`full-bleed ${styles.promises}`} aria-label={`Neden ${brand.name}`}>
        {PROMISES.map((promise) => (
          <li key={promise}>{promise}</li>
        ))}
      </ul>
    </>
  );
}
