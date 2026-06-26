namespace TechnicalAssessment.Data;

public interface IProductRepository
{
    Task<IReadOnlyDictionary<string, decimal>> GetPricesByNamesAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken);
}
