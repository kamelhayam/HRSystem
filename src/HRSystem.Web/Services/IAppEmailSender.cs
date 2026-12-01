namespace HRSystem.Web.Services
{
    public interface IAppEmailSender
    {
        Task SendEmailAsync(
            string recipientEmail,
            string subject,
            string htmlMessage);
    }
}