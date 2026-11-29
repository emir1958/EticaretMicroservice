using System.ComponentModel.DataAnnotations;

namespace EticaretMicroservice.Catalog.Api.Dtos;

public record ProductFilter
{
    [StringLength(100)]
    public string? Q { get; init; }

    public string? Category { get; init; }

    [Range(0, double.MaxValue)]
    public decimal? MinPrice { get; init; }

    // Üst sınır dahil değildir: 1000-2500 ve 2500-5000 aralıkları çakışmaz
    [Range(0, double.MaxValue)]
    public decimal? MaxPrice { get; init; }

    public bool OnSale { get; init; }
}

public record ProductQuery : ProductFilter
{
    // featured | price-asc | price-desc | name | discount; tanınmayan değer featured sayılır
    public string? Sort { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 50)]
    public int PageSize { get; init; } = 12;
}
