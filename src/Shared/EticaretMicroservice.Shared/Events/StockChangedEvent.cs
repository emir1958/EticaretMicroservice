namespace EticaretMicroservice.Shared.Events;

// Stock, bir ürünün müsait stoğu değişince yayınlar; Catalog bunu arama için okuma kopyasına yazar.
// Version her değişiklikte artar: mesajlar sırasız işlenebileceği için tüketici yalnızca daha yeni sürümü uygular.
public record StockChangedEvent
{
    public string ProductId { get; init; } = string.Empty;
    public int AvailableStock { get; init; }
    public long Version { get; init; }
}
