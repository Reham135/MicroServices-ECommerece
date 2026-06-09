using System.Security.Claims;
using Common.Exceptions;
using Common.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Commands;
using OrderService.Application.DTOs;
using OrderService.Application.Queries;
using OrderService.Domain.Aggregates;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IMediator mediator, ILogger<OrdersController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDto>>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();

        var command = new CreateOrderCommand(
            userId,
            request.ShippingAddress,
            request.Notes,
            request.Items.Select(i => new CreateOrderItemDto(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice
            )).ToList(),
            correlationId
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            ApiResponse<OrderDto>.SuccessResponse(result, "Order created successfully"));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetOrderByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            return NotFound(ApiResponse<OrderDto>.FailResponse("Order not found"));
        }

        // Users can only see their own orders unless they're admin
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (result.UserId != userId && !isAdmin)
        {
            return Forbid();
        }

        return Ok(ApiResponse<OrderDto>.SuccessResponse(result));
    }

    [HttpGet("my-orders")]
    public async Task<ActionResult<ApiResponse<OrderListDto>>> GetMyOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var query = new GetUserOrdersQuery(userId, page, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<OrderListDto>.SuccessResponse(result));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<OrderListDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAllOrdersQuery(page, pageSize, status);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<OrderListDto>.SuccessResponse(result));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<bool>>> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new CancelOrderCommand(id, userId);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(ApiResponse<bool>.SuccessResponse(result, "Order cancelled successfully"));
        }
        catch (ValidationException ex)
        {
            return BadRequest(ApiResponse<bool>.FailResponse(ex.Message));
        }
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateStatus(
        Guid id,
        [FromQuery] OrderStatus status,
        CancellationToken cancellationToken)
    {
        var command = new UpdateOrderStatusCommand(id, status);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<bool>.SuccessResponse(result, "Order status updated successfully"));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}

// Request DTOs for API
public record CreateOrderRequest(
    List<CreateOrderItemRequest> Items,
    string? ShippingAddress,
    string? Notes
);

public record CreateOrderItemRequest(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice
);
