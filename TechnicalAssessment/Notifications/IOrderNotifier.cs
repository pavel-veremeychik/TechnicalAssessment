namespace TechnicalAssessment.Notifications;

public interface IOrderNotifier
{
    Task<bool> SendOrderConfirmationAsync(string customerEmail, int orderId, decimal total, CancellationToken cancellationToken);
}
