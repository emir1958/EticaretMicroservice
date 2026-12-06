import { useCallback, useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { ArrowRight, ChevronLeft, ChevronRight } from "lucide-react";
import { brand } from "../../../config/brand";
import { useAsync } from "../../../shared/hooks/useAsync";
import Alert from "../../../shared/components/Alert";
import Button, { ButtonLink } from "../../../shared/components/Button";
import FilterTabs from "../../../shared/components/FilterTabs";
import IconButton from "../../../shared/components/IconButton";
import Picture from "../../../shared/components/Picture";
import Skeleton from "../../../shared/components/Skeleton";
import { formatPrice } from "../../../shared/utils/format";
import { getProductsWithStock } from "../api";
import { categoryOf, discountPercent, listCategories, sortProducts, UNCATEGORIZED } from "../catalogView";
import ProductGrid from "../components/ProductGrid";
import styles from "./HomePage.module.css";

const PROMISES = ["Ücretsiz kargo", "Stok senin için ayrılır", "Canlı sipariş takibi", "Güvenli ödeme"];

const HERO_IMAGE = "/home/hero.webp";
// Dikey ekranda yatay görsel kırpılmasın diye ayrı kompozisyon
const HERO_PORTRAIT_IMAGE = "/home/hero-portrait.webp";
const STORY_IMAGE = "/home/story.png";
const ALL = "";
const ROOMS = [
  {
    category: "Ev ve Masa",
    image: "/home/desk.webp",
    alt: "Ahşap masada kalemlerle dolu turkuaz kapüşonlu kalemlik, kupa ve defter",
    eyebrow: "Masanda",
    title: "Kalemlerin yeni evi",
  },
  {
    category: "Ev Dekoru",
    image: "/home/shelf.webp",
    alt: "Ahşap rafta kuru dallı dokulu vazo, kitapların üstünde mumluk ve bitkili oluklu saksı",
    eyebrow: "Rafında",
    title: "Sıcak bir köşe",
  },
];

const categoryLink = (name: string) => `/products?category=${encodeURIComponent(name)}`;

export default function HomePage() {
  const { data: products = [], error, isLoading, reload } = useAsync(getProductsWithStock, []);
  const [shelf, setShelf] = useState(ALL);
  const trackRef = useRef<HTMLDivElement>(null);
  const [edges, setEdges] = useState({ start: false, end: false });

  const featured = sortProducts(products, "featured");
  const inStock = featured.filter((p) => p.availableStock > 0);
  const withImage = inStock.filter((p) => p.imageUrl);
  // Ürün azken ikinci sahne aynı ürünleri tekrar gösterir
  const spotlights = withImage.slice(0, withImage.length > 6 ? 2 : 1);
  const onSale = inStock.filter((p) => discountPercent(p) !== null);
  const categories = listCategories(products).filter((c) => c.name !== UNCATEGORIZED);
  const shelfTabs = [{ value: ALL, label: "Tümü" }, ...categories.map((c) => ({ value: c.name, label: c.name }))];
  const shelfProducts = shelf === ALL ? inStock : inStock.filter((p) => categoryOf(p) === shelf);
  const rooms = ROOMS.filter((room) => categories.some((c) => c.name === room.category));

  // Kategori şeridinde sağa/sola kaydırılabilecek yer kaldı mı (okların açık/kapalı durumu)
  const updateEdges = useCallback(() => {
    const track = trackRef.current;
    if (!track) return;
    setEdges({
      start: track.scrollLeft > 1,
      end: track.scrollLeft + track.clientWidth < track.scrollWidth - 1,
    });
  }, []);

  useEffect(() => {
    updateEdges();
    window.addEventListener("resize", updateEdges);
    return () => window.removeEventListener("resize", updateEdges);
  }, [updateEdges, categories.length]);

  const scrollTrack = (direction: 1 | -1) => {
    const track = trackRef.current;
    if (track) track.scrollBy({ left: direction * track.clientWidth, behavior: "smooth" });
  };

  return (
    <>
      <section className={`full-bleed ${styles.hero}`}>
        <picture className={styles.heroMedia}>
          <source media="(max-aspect-ratio: 1/1)" srcSet={HERO_PORTRAIT_IMAGE} />
          <img src={HERO_IMAGE} alt="" />
        </picture>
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
            {/* Görsel kırpılmaz; iki yandaki boşluk görselin kenar sütunları esnetilerek doldurulur */}
            <span className={styles.spotlightEdge} style={{ backgroundImage: `url("${product.imageUrl}")` }} />
            <Picture src={product.imageUrl} alt="" width={960} className={styles.spotlightMedia} />
            <span
              className={`${styles.spotlightEdge} ${styles.spotlightEdgeEnd}`}
              style={{ backgroundImage: `url("${product.imageUrl}")` }}
            />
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
          <div className={`full-bleed ${styles.carousel}`}>
            <div ref={trackRef} className={styles.categories} onScroll={updateEdges}>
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
            <IconButton
              icon={ChevronLeft}
              label="Önceki kategoriler"
              className={`${styles.carouselArrow} ${styles.carouselPrev}`}
              disabled={!edges.start}
              onClick={() => scrollTrack(-1)}
            />
            <IconButton
              icon={ChevronRight}
              label="Sonraki kategoriler"
              className={`${styles.carouselArrow} ${styles.carouselNext}`}
              disabled={!edges.end}
              onClick={() => scrollTrack(1)}
            />
          </div>
        </section>
      )}

      {!error && (
        <section className={styles.section}>
          <div className={styles.sectionHead}>
            <h2 className={styles.sectionTitle}>Öne çıkanlar</h2>
            {categories.length > 1 && (
              <FilterTabs label="Kategori" tabs={shelfTabs} value={shelf} onChange={setShelf} />
            )}
            <Link to={shelf === ALL ? "/products" : categoryLink(shelf)} className={styles.sectionLink}>
              {shelf === ALL ? "Koleksiyonun tamamı" : `${shelf} kategorisinin tamamı`}{" "}
              <ArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
          <ProductGrid products={shelfProducts.slice(0, 8)} isLoading={isLoading} columns="wide" />
        </section>
      )}

      {rooms.length > 0 && (
        <section className={styles.section}>
          <div className={styles.sectionHead}>
            <h2 className={styles.sectionTitle}>Evinde nasıl durur</h2>
          </div>
          <div className={`full-bleed ${styles.rooms}`}>
            {rooms.map((room) => (
              <Link key={room.category} to={categoryLink(room.category)} className={styles.room}>
                <Picture src={room.image} alt={room.alt} width={960} className={styles.roomPicture} />
                <span className={styles.roomCaption}>
                  <span className={styles.eyebrow}>{room.eyebrow}</span>
                  <span className={styles.tileTitle}>{room.title}</span>
                  <span className={styles.sectionLink}>
                    {room.category} kategorisi <ArrowRight size={16} aria-hidden="true" />
                  </span>
                </span>
              </Link>
            ))}
          </div>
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
