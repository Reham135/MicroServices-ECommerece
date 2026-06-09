using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.DTOs;
using ProductService.Services;

namespace ProductService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProductListResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? category = null)
    {
        var result = await _productService.GetAllAsync(page, pageSize, category);
        return Ok(ApiResponse<ProductListResponse>.SuccessResponse(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetById(Guid id)
    {
        var result = await _productService.GetByIdAsync(id);
        if (result == null)
        {
            return NotFound(ApiResponse<ProductResponse>.FailResponse("Product not found"));
        }
        return Ok(ApiResponse<ProductResponse>.SuccessResponse(result));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> Create([FromBody] CreateProductRequest request)
    {
        var result = await _productService.CreateAsync(request);
        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            ApiResponse<ProductResponse>.SuccessResponse(result, "Product created successfully"));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> Update(Guid id, [FromBody] UpdateProductRequest request)
    {
        var result = await _productService.UpdateAsync(id, request);
        if (result == null)
        {
            return NotFound(ApiResponse<ProductResponse>.FailResponse("Product not found"));
        }
        return Ok(ApiResponse<ProductResponse>.SuccessResponse(result, "Product updated successfully"));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var result = await _productService.DeleteAsync(id);
        if (!result)
        {
            return NotFound(ApiResponse<bool>.FailResponse("Product not found"));
        }
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Product deleted successfully"));
    }

    [HttpPatch("{id:guid}/stock")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateStock(Guid id, [FromQuery] int quantity)
    {
        try
        {
            var result = await _productService.UpdateStockAsync(id, quantity);
            if (!result)
            {
                return NotFound(ApiResponse<bool>.FailResponse("Product not found"));
            }
            return Ok(ApiResponse<bool>.SuccessResponse(true, "Stock updated successfully"));
        }
        catch (Common.Exceptions.ValidationException ex)
        {
            return BadRequest(ApiResponse<bool>.FailResponse(ex.Message));
        }
    }
}
