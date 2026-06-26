using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public interface IPaymentStrategyResolver
{
    IPaymentStrategy? Resolve(PaymentMethod method);
}
