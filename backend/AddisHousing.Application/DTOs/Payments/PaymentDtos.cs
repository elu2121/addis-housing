namespace AddisHousing.Application.DTOs.Payments;

public class FeeQuoteDto
{
    public Guid ListingId { get; set; }
    public int PeriodDays { get; set; }
    public decimal BaseAmountEtb { get; set; }
    public bool IsBaseFeeDoubled { get; set; }
    public int DiscountPercent { get; set; }
    public string SelectedTier { get; set; } = "Free";
    public decimal TierAddOnAmountEtb { get; set; }
    public decimal AgentSurchargeAmountEtb { get; set; }
    public bool IsExpress { get; set; }
    public decimal ExpressAddOnAmountEtb { get; set; }
    public decimal FinalAmountEtb { get; set; }
    public int PriorPaidDistinctListingsCount { get; set; }
    public string Currency { get; set; } = "ETB";
}

public class InitializePaymentRequest
{
    public int PeriodDays { get; set; } = 15;
    public bool IsRenewal { get; set; }
    public string Tier { get; set; } = "Free";
    public bool IsExpress { get; set; }
    public string? ReturnUrl { get; set; }
}

public class InitializePaymentResponse
{
    public Guid PaymentId { get; set; }
    public string TxRef { get; set; } = string.Empty;
    public decimal AmountEtb { get; set; }
    public int DiscountPercent { get; set; }
    public decimal TierAddOnAmountEtb { get; set; }
    public decimal ExpressAddOnAmountEtb { get; set; }
    public string Currency { get; set; } = "ETB";
    public string CheckoutUrl { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class VerifyPaymentResponse
{
    public Guid PaymentId { get; set; }
    public Guid ListingId { get; set; }
    public string TxRef { get; set; } = string.Empty;
    public decimal AmountEtb { get; set; }
    public string Currency { get; set; } = "ETB";
    public string Status { get; set; } = string.Empty;
    public bool AlreadyVerified { get; set; }
}
