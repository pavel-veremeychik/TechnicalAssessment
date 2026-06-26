using FluentValidation;
using TechnicalAssessment.Common;
using TechnicalAssessment.Contracts;
using TechnicalAssessment.Services;

namespace TechnicalAssessment.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");

        group.MapPost("/", ProcessOrder);
        app.MapGet("/customers/{customerId:int}/orders", GetHistory).WithTags("Orders");

        return app;
    }

    private static async Task<IResult> ProcessOrder(
        ProcessOrderRequest request,
        IValidator<ProcessOrderRequest> validator,
        IOrderService orderService,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await orderService.ProcessAsync(request, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToProblem(result.ErrorType, result.Error);
    }

    private static async Task<IResult> GetHistory(
        int customerId,
        IOrderService orderService,
        CancellationToken cancellationToken)
    {
        var orders = await orderService.GetCustomerHistoryAsync(customerId, cancellationToken);
        return Results.Ok(orders);
    }

    private static IResult ToProblem(ErrorType errorType, string? error)
    {
        var statusCode = errorType switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.PaymentDeclined => StatusCodes.Status402PaymentRequired,
            _ => StatusCodes.Status409Conflict
        };

        return Results.Problem(detail: error, statusCode: statusCode);
    }
}
