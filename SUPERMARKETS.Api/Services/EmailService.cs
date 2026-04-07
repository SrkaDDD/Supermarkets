using MailKit.Net.Smtp;
using MimeKit;

namespace SUPERMARKETS.Api.Services
{
    public interface IEmailService
    {
        Task SendConfirmationEmailAsync(string toEmail, string firstName, string token);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendConfirmationEmailAsync(string toEmail, string firstName, string token)
        {
            var confirmUrl = $"https://api.napopustu.me/api/auth/confirm-email?token={Uri.EscapeDataString(token)}";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                _config["Smtp:FromName"] ?? "napopustu.me",
                _config["Smtp:From"] ?? "info@napopustu.me"));
            message.To.Add(new MailboxAddress(firstName, toEmail));
            message.Subject = "Potvrda email adrese — napopustu.me";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"<!DOCTYPE html>
<html>
<body style=""font-family:Arial,sans-serif;max-width:500px;margin:0 auto;padding:20px;"">
  <h2 style=""color:#E63946;"">Zdravo, {firstName}!</h2>
  <p>Hvala za registraciju na <strong>napopustu.me</strong> — aplikaciji za pametnu kupovinu.</p>
  <p>Klikni dugme ispod da potvrdiš svoju email adresu i aktiviraš nalog:</p>
  <p style=""text-align:center;margin:30px 0;"">
    <a href=""{confirmUrl}""
       style=""background:#E63946;color:white;padding:14px 28px;text-decoration:none;border-radius:8px;font-size:16px;display:inline-block;"">
      Potvrdi email adresu
    </a>
  </p>
  <p style=""color:#666;font-size:13px;"">Link važi 24 sata.</p>
  <p style=""color:#666;font-size:13px;"">Ako nisi kreirao nalog na napopustu.me, ignoriši ovaj email.</p>
  <hr style=""border:none;border-top:1px solid #eee;margin:20px 0;""/>
  <p style=""color:#999;font-size:12px;"">napopustu.me — pametna kupovina</p>
</body>
</html>"
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(
                _config["Smtp:Host"] ?? "smtp.hostinger.com",
                int.Parse(_config["Smtp:Port"] ?? "587"),
                MailKit.Security.SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(
                _config["Smtp:Username"],
                _config["Smtp:Password"]);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
