namespace TechnicalAssessment.Contracts;

public sealed record ProcessOrderResult(int OrderId, decimal Total, bool EmailSent);
