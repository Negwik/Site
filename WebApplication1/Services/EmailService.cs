// Services/EmailService.cs
using Microsoft.Extensions.Configuration;

namespace WebApplication1.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var smtpServer = _config["EmailSettings:SmtpServer"];
            var smtpPort = int.Parse(_config["EmailSettings:SmtpPort"]);
            var senderEmail = _config["EmailSettings:SenderEmail"];     // ваш@gmail.com
            var senderPassword = _config["EmailSettings:SenderPassword"];

            using var client = new System.Net.Mail.SmtpClient(smtpServer, smtpPort)
            {
                EnableSsl = true,
                Credentials = new System.Net.NetworkCredential(senderEmail, senderPassword)
            };

            // ✅ Отображаемое имя: "Приёмная комиссия"
            var fromAddress = new System.Net.Mail.MailAddress(senderEmail, "Приёмная комиссия");

            var mailMessage = new System.Net.Mail.MailMessage
            {
                From = fromAddress,
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
        }
    }
}