using System.Security.Claims;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs;
using PaymentService.Models;
using PaymentService.Services;

namespace PaymentService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IPaymentService paymentService, ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<PaymentResponse>>> GetById(Guid id)
    {
        var result = await _paymentService.GetByIdAsync(id);
        if (result == null)
        {
            return NotFound(ApiResponse<PaymentResponse>.FailResponse("Payment not found"));
        }

        // Users can only see their own payments unless they're admin
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (result.UserId != userId && !isAdmin)
        {
            return Forbid();
        }

        return Ok(ApiResponse<PaymentResponse>.SuccessResponse(result));
    }

    [HttpGet("order/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<PaymentResponse>>> GetByOrderId(Guid orderId)
    {
        var result = await _paymentService.GetByOrderIdAsync(orderId);
        if (result == null)
        {
            return NotFound(ApiResponse<PaymentResponse>.FailResponse("Payment not found for this order"));
        }

        // Users can only see their own payments unless they're admin
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (result.UserId != userId && !isAdmin)
        {
            return Forbid();
        }

        return Ok(ApiResponse<PaymentResponse>.SuccessResponse(result));
    }

    [HttpGet("my-payments")]
    public async Task<ActionResult<ApiResponse<PaymentListResponse>>> GetMyPayments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = GetCurrentUserId();
        var result = await _paymentService.GetByUserIdAsync(userId, page, pageSize);
        return Ok(ApiResponse<PaymentListResponse>.SuccessResponse(result));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<PaymentListResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] PaymentStatus? status = null)
    {
        var result = await _paymentService.GetAllAsync(page, pageSize, status);
        return Ok(ApiResponse<PaymentListResponse>.SuccessResponse(result));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}
