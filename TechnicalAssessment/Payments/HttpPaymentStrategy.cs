using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using TechnicalAssessment.Domain;

namespace TechnicalAssessment.Payments;

public abstract class HttpPaymentStrategy(HttpClient httpClient, ILogger logger) : IPaymentStrategy
{
    public abstract PaymentMethod Method { get; }

    public async Task<PaymentOutcome> ChargeAsync(decimal amount, CancellationToken cancellationToken)
    {
        try
        {
            // Each provider's full endpoint is configured as the typed client's BaseAddress
            // in Program.cs, so the relative URI here is intentionally empty.
            using var response = await httpClient.PostAsJsonAsync(
                requestUri: string.Empty,
                value: new ChargeRequest(amount),
                cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Payment provider returned {StatusCode} for {PaymentMethod}",
                    (int)response.StatusCode, Method);
                return PaymentOutcome.Declined($"provider_status_{(int)response.StatusCode}");
            }

            var body = await response.Content.ReadFromJsonAsync<ChargeResponse>(cancellationToken);
            return MapStatus(body?.Status, body?.Reference);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Payment request failed for {PaymentMethod}", Method);
            return PaymentOutcome.Declined("provider_unreachable");
        }
    }

    private PaymentOutcome MapStatus(string? status, string? reference) =>
        status?.ToLowerInvariant() switch
        {
            "succeeded" or "success" => PaymentOutcome.Succeeded(reference),
            "pending" => PaymentOutcome.Pending(reference),
            _ => PaymentOutcome.Declined(reference)
        };
}
