using System.Data;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Data;

public interface IOrderRepository
{
    Task<int> CreateAsync(Order order, IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetByCustomerAsync(int customerId, CancellationToken cancellationToken);
}
