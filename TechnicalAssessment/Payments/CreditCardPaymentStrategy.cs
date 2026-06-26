using Microsoft.Extensions.Logging;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public sealed class CreditCardPaymentStrategy(HttpClient httpClient, ILogger<CreditCardPaymentStrategy> logger)
    : HttpPaymentStrategy(httpClient, logger)
{
    public override PaymentMethod Method => PaymentMethod.CreditCard;
}
