using System.ComponentModel.DataAnnotations;

namespace TechnicalAssessment.Options;

public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    [Required]
    public string CreditCardChargeUrl { get; init; } = string.Empty;

    [Required]
    public string PayPalChargeUrl { get; init; } = string.Empty;

    [Range(1, 120)]
    public int RequestTimeoutSeconds { get; init; } = 10;
}
