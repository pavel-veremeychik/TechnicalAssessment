using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public sealed class PaymentStrategyResolver(IEnumerable<IPaymentStrategy> strategies) : IPaymentStrategyResolver
{
    private readonly IReadOnlyDictionary<PaymentMethod, IPaymentStrategy> _strategies =
        strategies.ToDictionary(s => s.Method);

    public IPaymentStrategy? Resolve(PaymentMethod method) =>
        _strategies.GetValueOrDefault(method);
}
