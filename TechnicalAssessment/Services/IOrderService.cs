using TechnicalAssessment.Common;
using TechnicalAssessment.Contracts;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Services;

public interface IOrderService
{
    Task<Result<ProcessOrderResult>> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetCustomerHistoryAsync(int customerId, CancellationToken cancellationToken);
}
