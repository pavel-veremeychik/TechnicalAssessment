using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public sealed class BankTransferPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.BankTransfer;

    public Task<PaymentOutcome> ChargeAsync(decimal amount, CancellationToken cancellationToken) =>
        Task.FromResult(PaymentOutcome.Pending());
}
