using System.Globalization;
using System.Text.RegularExpressions;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Settings;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EticaretMicroservice.Catalog.Api.Services
{
    public class ProductService : IProductService
    {
        // Kategorisi boş ürünler arayüzde bu adla listelenir ve bu adla filtrelenir
        public const string UncategorizedName = "Diğer";
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

        private readonly IMongoCollection<Product> _productCollection;

        public ProductService(IMongoClient client, IDatabaseSettings databaseSettings)
        {
            var database = client.GetDatabase(databaseSettings.DatabaseName);
            _productCollection = database.GetCollection<Product>(databaseSettings.ProductsCollectionName);
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            return await _productCollection.Find(product => true).ToListAsync();
        }

        public async Task<PagedProductsDto> SearchAsync(ProductQuery query, CancellationToken cancellationToken)
        {
            var filter = BuildFilter(query);

            // Name sıralaması Türkçe alfabeye göre olsun diye collation verilir (yoksa "Ç" ve "Ş" en sona düşer)
            var find = query.Sort == "name"
                ? _productCollection.Find(filter, new FindOptions { Collation = new Collation("tr") })
                : _productCollection.Find(filter);

            var itemsTask = find
                .Sort(BuildSort(query.Sort))
                .Skip((query.Page - 1) * query.PageSize)
                .Limit(query.PageSize)
                .ToListAsync(cancellationToken);
            var countTask = _productCollection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

            await Task.WhenAll(itemsTask, countTask);
            return new PagedProductsDto(itemsTask.Result, countTask.Result, query.Page, query.PageSize);
        }

        public async Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesAsync(ProductFilter filter, CancellationToken cancellationToken)
        {
            var groups = await _productCollection.Aggregate()
                .Match(BuildFilter(filter with { Category = null }))
                .Group(p => p.Category, g => new { Name = g.Key, Count = g.Count(), ImageUrl = g.Max(p => p.ImageUrl) })
                .ToListAsync(cancellationToken);

            return groups
                .GroupBy(g => string.IsNullOrEmpty(g.Name) ? UncategorizedName : g.Name)
                .Select(g => new CategorySummaryDto(g.Key, g.Sum(x => x.Count), g.Max(x => x.ImageUrl) ?? string.Empty))
                .OrderBy(c => c.Name == UncategorizedName)
                .ThenByDescending(c => c.Count)
                .ThenBy(c => c.Name, StringComparer.Create(TurkishCulture, ignoreCase: false))
                .ToList();
        }

        private static FilterDefinition<Product> BuildFilter(ProductFilter query)
        {
            var f = Builders<Product>.Filter;

            // Mağaza stokta olmayan ürünü listelemez (admin ekranları GetAll kullanır). Stok olayı hiç gelmemiş ürünlerde alan yoktur, onlar da elenir
            var filters = new List<FilterDefinition<Product>> { f.Gt(p => p.AvailableStock, 0) };

            if (!string.IsNullOrWhiteSpace(query.Category))
            {
                var category = query.Category.Trim();
                filters.Add(category == UncategorizedName
                    ? f.In(p => p.Category, new[] { string.Empty, UncategorizedName, null! })
                    : f.Eq(p => p.Category, category));
            }

            if (query.MinPrice is { } min)
                filters.Add(f.Gte(p => p.Price, min));
            if (query.MaxPrice is { } max)
                filters.Add(f.Lt(p => p.Price, max));
            if (query.OnSale)
                filters.Add(f.Ne(p => p.CompareAtPrice, null));

            // Her kelime ayrı ayrı geçmeli; Regex.Escape kullanıcının yazdığını düz metin yapar (regex enjeksiyonu / ReDoS)
            var terms = ProductSearchFields.Normalize(query.Q)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
                filters.Add(f.Regex(p => p.SearchText, new BsonRegularExpression(Regex.Escape(term))));

            return filters.Count == 0 ? f.Empty : f.And(filters);
        }

        // Eşit değerlerde sayfalar arası tekrar/atlama olmasın diye her sıralama _id ile biter
        private static SortDefinition<Product> BuildSort(string? sort)
        {
            var s = Builders<Product>.Sort;
            return sort switch
            {
                "price-asc" => s.Ascending(p => p.Price).Ascending(p => p.Id),
                "price-desc" => s.Descending(p => p.Price).Ascending(p => p.Id),
                "name" => s.Ascending(p => p.Name).Ascending(p => p.Id),
                "discount" => s.Descending(p => p.DiscountPercent).Ascending(p => p.Id),
                // Stok Stock servisinde olduğu için "önerilen" en yeni ürünler önde demektir
                _ => s.Descending(p => p.Id)
            };
        }

        public async Task<Product?> GetByIdAsync(string id)
        {
            return await _productCollection.Find(p => p.Id == id).FirstOrDefaultAsync();
        }
        public async Task<IReadOnlyList<Product>> GetByIdsAsync(string[] ids, CancellationToken cancellationToken)
        {
            return await _productCollection.Find(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
        }

        public async Task<bool> UpdateAsync(Product product)
        {
            ProductSearchFields.Apply(product);

            // ReplaceOne kullanılmaz: ürün okunduktan sonra gelen bir stok olayını eski değerle ezerdi.
            // Stok alanları (sahibi Stock olayları) $set'e dahil edilmez, geri kalan her şey yazılır
            var fields = product.ToBsonDocument();
            fields.Remove("_id");
            fields.Remove(nameof(Product.AvailableStock));
            fields.Remove(nameof(Product.StockVersion));

            var result = await _productCollection.UpdateOneAsync(
                p => p.Id == product.Id,
                new BsonDocumentUpdateDefinition<Product>(new BsonDocument("$set", fields)));
            return result.IsAcknowledged && result.MatchedCount > 0;
        }

        public async Task<bool> ApplyStockAsync(string productId, int availableStock, long version, CancellationToken cancellationToken)
        {
            var f = Builders<Product>.Filter;

            // Alan hiç yazılmamışsa (null/yok) ya da gelen sürüm daha yeniyse uygula; eski/aynı sürüm sessizce atlanır
            var filter = f.And(
                f.Eq(p => p.Id, productId),
                f.Or(f.Eq(p => p.StockVersion, (long?)null), f.Lt(p => p.StockVersion, version)));

            var before = await _productCollection.FindOneAndUpdateAsync(
                filter,
                Builders<Product>.Update
                    .Set(p => p.AvailableStock, availableStock)
                    .Set(p => p.StockVersion, version),
                new FindOneAndUpdateOptions<Product> { ReturnDocument = ReturnDocument.Before },
                cancellationToken);

            // Eşleşme yoksa ürün silinmiş ya da olay eski; görünürlük değişmedi
            return before is not null && (before.AvailableStock > 0) != (availableStock > 0);
        }
        public async Task<Product> CreateAsync(Product product)
        {
            ProductSearchFields.Apply(product);
            await _productCollection.InsertOneAsync(product);
            return product;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _productCollection.DeleteOneAsync(p => p.Id == id);
            return result.DeletedCount > 0;
        }
    }
}