using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using System.IO; // Path için gerekli
using System.Net.Mime; // ContentType için gerekli

namespace MyWebApp.Services
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; }
        public int SmtpPort { get; set; }
        public string SmtpUser { get; set; }
        public string SmtpPass { get; set; }
        public string FromEmail { get; set; }
        public string FromName { get; set; }
    }

    public interface IEmailSender
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
    }

    public class EmailSender : IEmailSender
    {
        private readonly EmailSettings _emailSettings;

        public EmailSender(IOptions<EmailSettings> emailSettings)
        {
            _emailSettings = emailSettings.Value;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            using var client = new SmtpClient(_emailSettings.SmtpHost, _emailSettings.SmtpPort)
            {
                Credentials = new NetworkCredential(_emailSettings.SmtpUser, _emailSettings.SmtpPass),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(_emailSettings.FromEmail, _emailSettings.FromName),
                Subject = subject,
                IsBodyHtml = true,
            };
            mailMessage.To.Add(toEmail);

            // Logo dosyasının yolu
            var logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "logo.png");

            // LinkedResource ile gömülü logo oluştur
            var inlineLogo = new LinkedResource(logoPath)
            {
                ContentId = "logoImage",
                ContentType = new ContentType("image/png"),
                TransferEncoding = TransferEncoding.Base64
            };

            // HTML alternate view oluştur
            var htmlView = AlternateView.CreateAlternateViewFromString(body, null, "text/html");

            // LinkedResource'u alternate view'a ekle
            htmlView.LinkedResources.Add(inlineLogo);

            // AlternateView mail'e ekle
            mailMessage.AlternateViews.Add(htmlView);

            // Gönder
            await client.SendMailAsync(mailMessage);
        }
    }
}