using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TechnicalAssessment.Options;

namespace TechnicalAssessment.Notifications;

public sealed class SmtpOrderNotifier(
    IOptions<SmtpOptions> options,
    ILogger<SmtpOrderNotifier> logger) : IOrderNotifier
{
    private readonly SmtpOptions _options = options.Value;

    public async Task<bool> SendOrderConfirmationAsync(
        string customerEmail,
        int orderId,
        decimal total,
        CancellationToken cancellationToken)
    {
        try
        {
            using var smtp = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                Credentials = new NetworkCredential(_options.Username, _options.Password)
            };

            using var message = new MailMessage(_options.FromAddress, customerEmail)
            {
                Subject = "Order Confirmation",
                Body = $"Your order #{orderId} has been placed. Total: {total:C}"
            };

            await smtp.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
        {
            logger.LogError(ex, "Failed to send confirmation email for order {OrderId}", orderId);
            return false;
        }
    }
}
