using System.Security.Claims;
using AddisHousing.Application.DTOs.Payments;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet("listings/{id:guid}/fee-quote")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetFeeQuote(Guid id, [FromQuery] int periodDays = 30, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _paymentService.GetFeeQuoteAsync(ownerId, id, periodDays, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPost("listings/{id:guid}/pay")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> InitializePayment(Guid id, [FromBody] InitializePaymentRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _paymentService.InitializePaymentAsync(ownerId, id, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpGet("payments/verify/{txRef}")]
    public async Task<IActionResult> VerifyPayment(string txRef, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var requesterId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _paymentService.VerifyPaymentAsync(requesterId, txRef, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }
}
