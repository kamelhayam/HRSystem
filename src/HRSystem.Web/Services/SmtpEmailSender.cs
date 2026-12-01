using System.Net;
using System.Net.Mail;

namespace HRSystem.Web.Services
{
    public class SmtpEmailSender : IAppEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(
            IConfiguration configuration,
            ILogger<SmtpEmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(
            string recipientEmail,
            string subject,
            string htmlMessage)
        {
            var host =
                _configuration["Email:SmtpHost"];

            var portValue =
                _configuration["Email:SmtpPort"];

            var senderEmail =
                _configuration["Email:SenderEmail"];

            var senderName =
                _configuration["Email:SenderName"];

            var userName =
                _configuration["Email:UserName"];

            var password =
                _configuration["Email:Password"];

            var enableSslValue =
                _configuration["Email:EnableSsl"];

            if (string.IsNullOrWhiteSpace(host))
            {
                throw new InvalidOperationException(
                    "Email:SmtpHost is not configured.");
            }

            if (!int.TryParse(portValue, out var port))
            {
                port = 587;
            }

            if (string.IsNullOrWhiteSpace(senderEmail))
            {
                throw new InvalidOperationException(
                    "Email:SenderEmail is not configured.");
            }

            bool.TryParse(
                enableSslValue,
                out var enableSsl);

            using var message = new MailMessage
            {
                From = new MailAddress(
                    senderEmail,
                    string.IsNullOrWhiteSpace(senderName)
                        ? "HR System"
                        : senderName),

                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };

            message.To.Add(recipientEmail);

            using var smtpClient =
                new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    DeliveryMethod =
                        SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(
                        userName,
                        password)
                };

            try
            {
                await smtpClient.SendMailAsync(message);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to send email to {RecipientEmail}.",
                    recipientEmail);

                throw;
            }
        }
    }
}