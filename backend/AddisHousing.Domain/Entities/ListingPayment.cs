using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class ListingPayment
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public string TxRef { get; set; } = string.Empty;
    public int PeriodDays { get; set; } = 30;
    public decimal BaseAmountEtb { get; set; }
    public int DiscountPercent { get; set; }
    public ListingTier RequestedTier { get; set; } = ListingTier.Free;
    public decimal TierAddOnAmountEtb { get; set; }
    public bool IsExpress { get; set; }
    public decimal ExpressAddOnAmountEtb { get; set; }
    public decimal AmountEtb { get; set; }
    public string Currency { get; set; } = "ETB";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? CheckoutUrl { get; set; }
    public bool IsRenewal { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
