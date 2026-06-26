using FluentValidation;
using TechnicalAssessment.Contracts;

namespace TechnicalAssessment.Validation;

public sealed class ProcessOrderRequestValidator : AbstractValidator<ProcessOrderRequest>
{
    public ProcessOrderRequestValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0);

        RuleFor(x => x.CustomerEmail)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one item is required.");

        RuleForEach(x => x.Items)
            .NotEmpty().WithMessage("Item name cannot be empty.");

        RuleFor(x => x.Discount)
            .InclusiveBetween(0m, 1m).WithMessage("Discount must be a fraction between 0 and 1.");

        RuleFor(x => x.PaymentMethod)
            .IsInEnum();
    }
}
