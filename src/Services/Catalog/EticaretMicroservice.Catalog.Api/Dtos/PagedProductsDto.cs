using EticaretMicroservice.Catalog.Api.Models;

namespace EticaretMicroservice.Catalog.Api.Dtos;

public record PagedProductsDto(IReadOnlyList<Product> Items, long TotalCount, int Page, int PageSize);

public record CategorySummaryDto(string Name, int Count, string ImageUrl);
