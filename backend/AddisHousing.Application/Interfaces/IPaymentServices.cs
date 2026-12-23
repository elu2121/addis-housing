using AddisHousing.Application.DTOs.Payments;

namespace AddisHousing.Application.Interfaces;

public record ChapaInitResult(bool Succeeded, string? CheckoutUrl, string? ErrorMessage);
public record ChapaVerifyResult(bool Succeeded, bool IsPaid, string? TxRef, decimal Amount, string? Currency, string? ErrorMessage);

public interface IChapaPaymentService
{
    Task<ChapaInitResult> InitializeAsync(
        string txRef,
        decimal amountEtb,
        string currency,
        string email,
        string firstName,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    Task<ChapaVerifyResult> VerifyAsync(string txRef, CancellationToken cancellationToken = default);
}

public interface IPaymentService
{
    Task<ServiceResult<FeeQuoteDto>> GetFeeQuoteAsync(Guid ownerId, Guid listingId, int periodDays, string tier = "Free", bool isExpress = false, CancellationToken cancellationToken = default);
    Task<ServiceResult<InitializePaymentResponse>> InitializePaymentAsync(Guid ownerId, Guid listingId, InitializePaymentRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<VerifyPaymentResponse>> VerifyPaymentAsync(Guid requesterId, string txRef, CancellationToken cancellationToken = default);
}
