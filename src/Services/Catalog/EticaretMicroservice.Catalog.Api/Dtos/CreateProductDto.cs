namespace EticaretMicroservice.Catalog.Api.Dtos;

public record CreateProductDto
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int InitialStock { get; init; } = 0; 
    public string ImageUrl { get; set; } = string.Empty;
    public string? Category { get; init; }
    public string? Material { get; init; }
    public string? Dimensions { get; init; }
    public string? Color { get; init; }
    public decimal? CompareAtPrice { get; init; }
}
