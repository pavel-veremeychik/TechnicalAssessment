using Microsoft.Extensions.Logging;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public sealed class PayPalPaymentStrategy(HttpClient httpClient, ILogger<PayPalPaymentStrategy> logger)
    : HttpPaymentStrategy(httpClient, logger)
{
    public override PaymentMethod Method => PaymentMethod.PayPal;
}
