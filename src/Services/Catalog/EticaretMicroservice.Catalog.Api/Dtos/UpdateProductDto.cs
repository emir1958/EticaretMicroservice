namespace EticaretMicroservice.Catalog.Api.Dtos;

public record UpdateProductDto
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string? ImageUrl { get; set; }
    public string? Category { get; init; }
    public string? Material { get; init; }
    public string? Dimensions { get; init; }
    public string? Color { get; init; }
    public decimal? CompareAtPrice { get; init; }
}
