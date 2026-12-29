import { describe, expect, it } from "vitest";
import {
  UNCATEGORIZED,
  discountPercent,
  listCategories,
  normalizeText,
  sortProducts,
  stockStateOf,
  toProductSearchParams,
} from "./catalogView";
import type { ProductWithStock } from "./types";

const product = (overrides: Partial<ProductWithStock> & { id: string }): ProductWithStock => ({
  name: `Ürün ${overrides.id}`,
  description: "",
  material: "",
  dimensions: "",
  color: "",
  spinFrames: [],
  price: 1000,
  imageUrl: "",
  category: "Elektronik",
  compareAtPrice: null,
  isSample: false,
  availableStock: 10,
  ...overrides,
});

describe("normalizeText", () => {
  it("Türkçe karakterleri ASCII karşılığına indirger", () => {
    expect(normalizeText("Işık")).toBe("isik");
    expect(normalizeText("ÇANTA")).toBe("canta");
    expect(normalizeText("İstanbul Şehir Öğretmen Ürün Göz")).toBe("istanbul sehir ogretmen urun goz");
  });
});

describe("discountPercent", () => {
  it("liste fiyatı satış fiyatından yüksekse yüzdeyi yuvarlayarak döner", () => {
    expect(discountPercent(product({ id: "1", price: 750, compareAtPrice: 1000 }))).toBe(25);
    expect(discountPercent(product({ id: "2", price: 666, compareAtPrice: 1000 }))).toBe(33);
  });

  it("liste fiyatı yoksa ya da satış fiyatından yüksek değilse indirim yoktur", () => {
    expect(discountPercent(product({ id: "1", compareAtPrice: null }))).toBeNull();
    expect(discountPercent(product({ id: "2", price: 1000, compareAtPrice: 1000 }))).toBeNull();
    expect(discountPercent(product({ id: "3", price: 1000, compareAtPrice: 900 }))).toBeNull();
  });
});

describe("stockStateOf", () => {
  it("0 ve altı tükendi, 5 ve altı azaldı, üstü stokta sayılır", () => {
    expect(stockStateOf(0)).toBe("out");
    expect(stockStateOf(-1)).toBe("out");
    expect(stockStateOf(1)).toBe("low");
    expect(stockStateOf(5)).toBe("low");
    expect(stockStateOf(6)).toBe("in");
  });
});

describe("listCategories", () => {
  it("kalabalık kategoriyi öne alır, 'Diğer' her zaman sonda kalır", () => {
    const categories = listCategories([
      product({ id: "1", category: "Giyim" }),
      product({ id: "2", category: "" }),
      product({ id: "3", category: "" }),
      product({ id: "4", category: "Elektronik" }),
      product({ id: "5", category: "Elektronik" }),
    ]);

    expect(categories.map((c) => [c.name, c.count])).toEqual([
      ["Elektronik", 2],
      ["Giyim", 1],
      [UNCATEGORIZED, 2],
    ]);
  });

  it("kategorinin görseli, görseli olan ilk üründen alınır", () => {
    const [category] = listCategories([
      product({ id: "1", imageUrl: "" }),
      product({ id: "2", imageUrl: "https://img/2.jpg" }),
    ]);

    expect(category.imageUrl).toBe("https://img/2.jpg");
  });
});

describe("toProductSearchParams", () => {
  it("fiyat sınırlarını, indirim filtresini ve sayfayı aktarır", () => {
    const params = new URLSearchParams("q=Işık&category=Diğer&price=200-500&sale=1&sort=price-asc&page=8");

    expect(toProductSearchParams(params, 12)).toEqual({
      q: "Işık",
      category: "Diğer",
      minPrice: 200,
      maxPrice: 500,
      onSale: true,
      sort: "price-asc",
      page: 8,
      pageSize: 12,
    });
  });

  it("üst sınırı açık fiyat aralığında maxPrice göndermez", () => {
    const params = toProductSearchParams(new URLSearchParams("price=500-"), 12);

    expect(params.minPrice).toBe(500);
    expect(params.maxPrice).toBeUndefined();
  });

  it.each(["featured", "gecersiz"])("%s sıralamasını göndermez", (sort) => {
    expect(toProductSearchParams(new URLSearchParams({ sort }), 12).sort).toBeUndefined();
  });

  it.each(["", "abc", "0", "-3", "2.5", "Infinity"])("geçersiz sayfayı (%s) 1 yapar", (page) => {
    expect(toProductSearchParams(new URLSearchParams({ page }), 12).page).toBe(1);
  });
});

describe("sortProducts", () => {
  const products = [
    product({ id: "pahali", name: "B", price: 3000 }),
    product({ id: "ucuz", name: "A", price: 100 }),
    product({ id: "indirimli", name: "C", price: 500, compareAtPrice: 1000 }),
  ];
  const ids = (list: ProductWithStock[]) => list.map((p) => p.id);

  it("fiyata göre artan ve azalan sıralar", () => {
    expect(ids(sortProducts(products, "price-asc"))).toEqual(["ucuz", "indirimli", "pahali"]);
    expect(ids(sortProducts(products, "price-desc"))).toEqual(["pahali", "indirimli", "ucuz"]);
  });

  it("indirim oranına göre en yüksek indirim başta", () => {
    expect(ids(sortProducts(products, "discount"))[0]).toBe("indirimli");
  });

  it("önerilen sırada stoktakiler, aralarında indirimliler önce gelir; tükenenler sona kalır", () => {
    const mixed = [
      product({ id: "tukenen-indirimli", availableStock: 0, price: 500, compareAtPrice: 1000 }),
      product({ id: "normal" }),
      product({ id: "indirimli", price: 500, compareAtPrice: 1000 }),
    ];

    expect(ids(sortProducts(mixed, "featured"))).toEqual(["indirimli", "normal", "tukenen-indirimli"]);
  });

  it("girdi dizisini değiştirmez", () => {
    const before = ids(products);
    sortProducts(products, "price-asc");
    expect(ids(products)).toEqual(before);
  });
});
