using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;

namespace EticaretMicroservice.Catalog.Api.Services
{
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<PagedProductsDto> SearchAsync(ProductQuery query, CancellationToken cancellationToken);
        Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesAsync(ProductFilter filter, CancellationToken cancellationToken);
        Task<IReadOnlyList<Product>> GetByIdsAsync(string[] ids, CancellationToken cancellationToken);

        Task<Product?> GetByIdAsync(string id);
        Task<Product> CreateAsync(Product product);
        Task<bool> UpdateAsync(Product product); 
        Task<bool> DeleteAsync(string id);
    }
}
