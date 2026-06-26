using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TechnicalAssessment.Common;
using TechnicalAssessment.Contracts;
using TechnicalAssessment.Data;
using TechnicalAssessment.Domain;
using TechnicalAssessment.Notifications;
using TechnicalAssessment.Payments;

namespace TechnicalAssessment.Services;

public sealed class OrderService(
    IProductRepository productRepository,
    IOrderRepository orderRepository,
    IPaymentStrategyResolver paymentResolver,
    IOrderNotifier notifier,
    IDbConnectionFactory connectionFactory,
    ILogger<OrderService> logger) : IOrderService
{
    public async Task<Result<ProcessOrderResult>> ProcessAsync(
        ProcessOrderRequest request,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["CustomerId"] = request.CustomerId,
            ["PaymentMethod"] = request.PaymentMethod,
            ["ItemCount"] = request.Items.Count
        });

        var strategy = paymentResolver.Resolve(request.PaymentMethod);
        if (strategy is null)
        {
            return LogAndReturn(
                Result<ProcessOrderResult>.Failure(
                    $"Unsupported payment method: {request.PaymentMethod}", ErrorType.Validation),
                stopwatch, paymentStatus: null, emailSent: false);
        }

        var prices = await productRepository.GetPricesByNamesAsync(request.Items, cancellationToken);

        var unknownItems = request.Items.Where(i => !prices.ContainsKey(i)).Distinct().ToList();
        if (unknownItems.Count > 0)
        {
            return LogAndReturn(
                Result<ProcessOrderResult>.Failure(
                    $"Unknown products: {string.Join(", ", unknownItems)}", ErrorType.NotFound),
                stopwatch, paymentStatus: null, emailSent: false);
        }

        var subtotal = request.Items.Sum(item => prices[item]);
        var total = ApplyDiscount(subtotal, request.Discount);

        // Charge before persisting so we don't store an order we couldn't collect on.
        // The trade-off: a successful charge followed by a failed insert leaves money
        // stranded - a production system would need an idempotency key or an outbox here.
        var payment = await strategy.ChargeAsync(total, cancellationToken);
        if (payment.Status == PaymentStatus.Declined)
        {
            return LogAndReturn(
                Result<ProcessOrderResult>.Failure("Payment declined", ErrorType.PaymentDeclined),
                stopwatch, payment.Status, emailSent: false);
        }

        var order = new Order
        {
            CustomerId = request.CustomerId,
            Total = total,
            PaymentMethod = request.PaymentMethod,
            Status = payment.Status == PaymentStatus.Succeeded ? OrderStatus.Completed : OrderStatus.Pending
        };

        int orderId;
        using (var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken))
        using (var transaction = connection.BeginTransaction())
        {
            try
            {
                orderId = await orderRepository.CreateAsync(order, connection, transaction, cancellationToken);
                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                logger.LogError(ex, "Failed to persist order; transaction rolled back");
                throw;
            }
        }

        // Notify after the transaction commits - a slow or failing SMTP call should never
        // hold the DB transaction open or roll back an order that was already paid for.
        var emailSent = await notifier.SendOrderConfirmationAsync(
            request.CustomerEmail, orderId, total, cancellationToken);

        return LogAndReturn(
            Result<ProcessOrderResult>.Success(new ProcessOrderResult(orderId, total, emailSent)),
            stopwatch, payment.Status, emailSent, orderId, total);
    }

    public Task<IReadOnlyList<Order>> GetCustomerHistoryAsync(
        int customerId,
        CancellationToken cancellationToken) =>
        orderRepository.GetByCustomerAsync(customerId, cancellationToken);

    private static decimal ApplyDiscount(decimal subtotal, decimal discount)
    {
        var total = discount <= 0 ? subtotal : subtotal - (subtotal * discount);
        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    private Result<ProcessOrderResult> LogAndReturn(
        Result<ProcessOrderResult> result,
        Stopwatch stopwatch,
        PaymentStatus? paymentStatus,
        bool emailSent,
        int? orderId = null,
        decimal? total = null)
    {
        stopwatch.Stop();
        logger.LogInformation(
            "Order processing finished. Outcome={Outcome} ErrorType={ErrorType} OrderId={OrderId} " +
            "Total={Total} PaymentStatus={PaymentStatus} EmailSent={EmailSent} DurationMs={DurationMs}",
            result.IsSuccess ? "Success" : "Failure",
            result.ErrorType,
            orderId,
            total,
            paymentStatus,
            emailSent,
            stopwatch.ElapsedMilliseconds);

        return result;
    }
}
