using ProductService.DTOs;

namespace ProductService.Services;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request);
    Task<ProductResponse?> GetByIdAsync(Guid id);
    Task<ProductListResponse> GetAllAsync(int page = 1, int pageSize = 10, string? category = null);
    Task<ProductResponse?> UpdateAsync(Guid id, UpdateProductRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> UpdateStockAsync(Guid id, int quantity);
}
