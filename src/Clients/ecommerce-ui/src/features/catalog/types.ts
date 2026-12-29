export interface Product {
  id: string;
  name: string;
  description: string;
  price: number;
  imageUrl: string;
  // Boş olabilir: eski ürünlerde kategori yok (arayüzde "Diğer" altında gösterilir)
  category: string;
  material: string;
  dimensions: string;
  color: string;
  // 360° görünüm kareleri, ürün etrafında sırayla; boşsa yalnızca ana görsel gösterilir
  spinFrames: string[];
  // İndirim öncesi liste fiyatı; yalnızca price'tan büyükse doludur
  compareAtPrice: number | null;
  // Geliştirme ortamındaki seed ile eklenen örnek ürün
  isSample: boolean;
}

export interface ProductWithStock extends Product {
  availableStock: number;
}

export interface ProductInput {
  name: string;
  description: string;
  price: number;
  imageUrl: string;
  category: string;
  material: string;
  dimensions: string;
  color: string;
  compareAtPrice: number | null;
}

export interface NewProductInput extends ProductInput {
  initialStock: number;
}

export interface Category {
  name: string;
  count: number;
  imageUrl: string;
}

export interface PagedProducts<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface CategoryFilters {
  q?: string;
  minPrice?: number;
  maxPrice?: number;
  onSale?: boolean;
}

export interface ProductSearchParams extends CategoryFilters {
  category?: string;
  sort?: "price-asc" | "price-desc" | "name" | "discount";
  page: number;
  pageSize: number;
}
