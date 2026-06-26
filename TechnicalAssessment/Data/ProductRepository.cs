using Dapper;

namespace TechnicalAssessment.Data;

public sealed class ProductRepository(IDbConnectionFactory connectionFactory) : IProductRepository
{
    public async Task<IReadOnlyDictionary<string, decimal>> GetPricesByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0)
        {
            return new Dictionary<string, decimal>();
        }

        const string sql = "SELECT Name, Price FROM Products WHERE Name IN @Names";

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<(string Name, decimal Price)>(
            new CommandDefinition(sql, new { Names = names }, cancellationToken: cancellationToken));

        return rows.ToDictionary(r => r.Name, r => r.Price, StringComparer.Ordinal);
    }
}
