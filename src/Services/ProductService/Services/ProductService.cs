using Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using ProductService.Data;
using ProductService.DTOs;
using ProductService.Models;

namespace ProductService.Services;

public class ProductServiceImpl : IProductService
{
    private readonly ProductDbContext _context;
    private readonly ILogger<ProductServiceImpl> _logger;

    public ProductServiceImpl(ProductDbContext context, ILogger<ProductServiceImpl> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            Category = request.Category,
            ImageUrl = request.ImageUrl
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Product created: {ProductId} - {ProductName}", product.Id, product.Name);

        return MapToResponse(product);
    }

    public async Task<ProductResponse?> GetByIdAsync(Guid id)
    {
        var product = await _context.Products.FindAsync(id);
        return product == null ? null : MapToResponse(product);
    }

    public async Task<ProductListResponse> GetAllAsync(int page = 1, int pageSize = 10, string? category = null)
    {
        var query = _context.Products.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category == category);
        }

        var totalCount = await query.CountAsync();

        var products = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => MapToResponse(p))
            .ToListAsync();

        return new ProductListResponse(products, totalCount, page, pageSize);
    }

    public async Task<ProductResponse?> UpdateAsync(Guid id, UpdateProductRequest request)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return null;

        if (!string.IsNullOrWhiteSpace(request.Name))
            product.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Description))
            product.Description = request.Description;

        if (request.Price.HasValue)
            product.Price = request.Price.Value;

        if (request.StockQuantity.HasValue)
            product.StockQuantity = request.StockQuantity.Value;

        if (!string.IsNullOrWhiteSpace(request.Category))
            product.Category = request.Category;

        if (request.ImageUrl != null)
            product.ImageUrl = request.ImageUrl;

        if (request.IsActive.HasValue)
            product.IsActive = request.IsActive.Value;

        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Product updated: {ProductId}", product.Id);

        return MapToResponse(product);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;

        // Soft delete
        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Product deleted (soft): {ProductId}", id);

        return true;
    }

    public async Task<bool> UpdateStockAsync(Guid id, int quantity)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;

        if (product.StockQuantity + quantity < 0)
        {
            throw new ValidationException("Insufficient stock");
        }

        product.StockQuantity += quantity;
        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Product stock updated: {ProductId}, Change: {Quantity}, New: {NewStock}",
            id, quantity, product.StockQuantity);

        return true;
    }

    private static ProductResponse MapToResponse(Product product)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.Category,
            product.ImageUrl,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt
        );
    }
}
