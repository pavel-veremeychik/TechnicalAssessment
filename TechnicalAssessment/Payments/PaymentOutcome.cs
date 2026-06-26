namespace TechnicalAssessment.Payments;

public sealed record PaymentOutcome(PaymentStatus Status, string? Reference)
{
    public static PaymentOutcome Succeeded(string? reference = null) => new(PaymentStatus.Succeeded, reference);
    public static PaymentOutcome Pending(string? reference = null) => new(PaymentStatus.Pending, reference);
    public static PaymentOutcome Declined(string? reason = null) => new(PaymentStatus.Declined, reason);
}
