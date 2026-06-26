using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public interface IPaymentStrategy
{
    PaymentMethod Method { get; }

    Task<PaymentOutcome> ChargeAsync(decimal amount, CancellationToken cancellationToken);
}
