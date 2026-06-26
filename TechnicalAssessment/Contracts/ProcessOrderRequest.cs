using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Contracts;

public sealed record ProcessOrderRequest(
    int CustomerId,
    string CustomerEmail,
    IReadOnlyList<string> Items,
    PaymentMethod PaymentMethod,
    decimal Discount);
