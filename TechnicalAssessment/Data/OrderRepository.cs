using System.Data;
using Dapper;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Data;

public sealed class OrderRepository(IDbConnectionFactory connectionFactory) : IOrderRepository
{
    public async Task<int> CreateAsync(
        Order order,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO Orders (CustomerId, Total, Status, PaymentMethod)
            OUTPUT INSERTED.Id
            VALUES (@CustomerId, @Total, @Status, @PaymentMethod);
            """;

        var parameters = new
        {
            order.CustomerId,
            order.Total,
            Status = order.Status.ToString(),
            PaymentMethod = order.PaymentMethod.ToString()
        };

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<Order>> GetByCustomerAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT Id, CustomerId, Total, Status, PaymentMethod
            FROM Orders
            WHERE CustomerId = @CustomerId;
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var orders = await connection.QueryAsync<Order>(
            new CommandDefinition(sql, new { CustomerId = customerId }, cancellationToken: cancellationToken));

        return [.. orders];
    }
}
