using TechnicalAssessment.Payments;

namespace TechnicalAssessment.Endpoints;

public static class MockPaymentEndpoints
{
    public static IEndpointRouteBuilder MapMockPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/mock/payments").WithTags("Mock Payments");

        group.MapPost("/credit-card/charge", (ChargeRequest request) =>
            Results.Ok(new ChargeResponse("succeeded", $"cc_{Guid.NewGuid():N}")));

        group.MapPost("/paypal/charge", (ChargeRequest request) =>
            request.Amount > 10000m
                ? Results.Ok(new ChargeResponse("declined", "limit_exceeded"))
                : Results.Ok(new ChargeResponse("succeeded", $"pp_{Guid.NewGuid():N}")));

        return app;
    }
}
