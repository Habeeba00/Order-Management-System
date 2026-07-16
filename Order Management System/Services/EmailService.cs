using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Order_Management_System.Helpers;

namespace Order_Management_System.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        public async Task SendOrderStatusChangedEmailAsync(string customerEmail, int orderId, string newStatus)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(customerEmail));
                message.Subject = $"Order #{orderId} Status Update";

                message.Body = new TextPart("plain")
                {
                    Text = $"Hello,\n\nYour order #{orderId} status has been updated to: {newStatus}.\n\nThank you for shopping with us."
                };

                using var client = new SmtpClient();

                await client.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.SmtpPort, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_emailSettings.SenderEmail, _emailSettings.SenderPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully to {Email} for Order #{OrderId}", customerEmail, orderId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email} for Order #{OrderId}", customerEmail, orderId);
            }
        }
    }
}