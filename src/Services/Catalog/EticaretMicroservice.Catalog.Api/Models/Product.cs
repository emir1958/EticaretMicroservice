using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace EticaretMicroservice.Catalog.Api.Models
{
    public class Product
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("Name")]
        public string Name { get; set; } = null!;

        [BsonElement("Description")]
        public string Description { get; set; } = null!;

        [BsonElement("Price")]
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Material { get; set; } = string.Empty;
        public string Dimensions { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;

        // 360° görünüm kareleri (ürün etrafında eşit açılarla, sırayla). Boşsa ürünün yalnızca ana görseli vardır.
        public List<string> SpinFrames { get; set; } = new();

        // İndirim öncesi liste fiyatı (yalnızca gösterim). Satış fiyatı her zaman Price'tır; Order bunu doğrular.
        public decimal? CompareAtPrice { get; set; }

        public bool IsSample { get; set; }

        // Kayıtta ProductSearchFields hesaplar; yalnızca arama ve sıralama için tutulur
        [JsonIgnore]
        public string SearchText { get; set; } = string.Empty;

        [JsonIgnore]
        public int DiscountPercent { get; set; }

        // Stock servisinin StockChangedEvent'inden beslenen okuma kopyası; yalnızca mağaza aramasında stokta olmayanı elemek için.
        // Stoğun sahibi Stock'tur (API'de gösterilmez). StockVersion boşsa henüz hiç stok olayı gelmemiştir.
        [JsonIgnore]
        public int AvailableStock { get; set; }

        [JsonIgnore]
        public long? StockVersion { get; set; }
    }
}
