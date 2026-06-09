using System.ComponentModel.DataAnnotations;

namespace ProductService.DTOs;

public record CreateProductRequest(
    [Required] string Name,
    [Required] string Description,
    [Required][Range(0.01, double.MaxValue)] decimal Price,
    [Required][Range(0, int.MaxValue)] int StockQuantity,
    [Required] string Category,
    string? ImageUrl
);

public record UpdateProductRequest(
    string? Name,
    string? Description,
    decimal? Price,
    int? StockQuantity,
    string? Category,
    string? ImageUrl,
    bool? IsActive
);

public record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    string Category,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record ProductListResponse(
    List<ProductResponse> Products,
    int TotalCount,
    int Page,
    int PageSize
);
