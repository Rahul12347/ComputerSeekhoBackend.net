using DotNetRest.Models;
using DotNetRest.Service;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace DotNetRest.Service.Impl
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

        public async Task<bool> SendContactUsEmailAsync(ContactUs contactUs)
        {
            try
            {
                _logger.LogInformation($"Starting email send for contact from {contactUs.Name}");
                _logger.LogInformation($"Email settings - Server: {_emailSettings.SmtpServer}, Port: {_emailSettings.SmtpPort}, From: {_emailSettings.SenderEmail}, Admin: {_emailSettings.AdminEmail}");
                
                var subject = $"New Contact Us Message from {contactUs.Name}";
                var body = GenerateContactUsEmailBody(contactUs);

                // Send to admin
                _logger.LogInformation($"Sending admin email to: {_emailSettings.AdminEmail}");
                var adminResult = await SendEmailAsync(_emailSettings.AdminEmail, subject, body, true);
                _logger.LogInformation($"Admin email result: {adminResult}");

                // Send confirmation to user
                if (!string.IsNullOrEmpty(contactUs.Email))
                {
                    _logger.LogInformation($"Sending user confirmation email to: {contactUs.Email}");
                    var userSubject = "Thank you for contacting us";
                    var userBody = GenerateUserConfirmationEmailBody(contactUs);
                    var userResult = await SendEmailAsync(contactUs.Email, userSubject, userBody, true);
                    _logger.LogInformation($"User email result: {userResult}");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending contact us email");
                return false;
            }
        }

        public async Task<bool> SendEmailAsync(string to, string subject, string body, bool isHtml = false)
        {
            return await SendEmailAsync(to, "", subject, body, isHtml);
        }

        public async Task<bool> SendEmailAsync(string to, string cc, string subject, string body, bool isHtml = false)
        {
            try
            {
                Console.WriteLine($"=== EMAIL DEBUG START ===");
                Console.WriteLine($"Attempting to send email to: {to}");
                Console.WriteLine($"SMTP Server: {_emailSettings.SmtpServer}:{_emailSettings.SmtpPort}");
                Console.WriteLine($"From: {_emailSettings.SenderEmail}");
                Console.WriteLine($"Password length: {_emailSettings.SenderPassword?.Length ?? 0}");
                Console.WriteLine($"Password: {_emailSettings.SenderPassword}");
                Console.WriteLine($"UseStartTls: {_emailSettings.UseStartTls}");
                Console.WriteLine($"EnableSsl: {_emailSettings.EnableSsl}");
                
                _logger.LogInformation($"Attempting to send email to: {to}");
                _logger.LogInformation($"SMTP Server: {_emailSettings.SmtpServer}:{_emailSettings.SmtpPort}");
                _logger.LogInformation($"From: {_emailSettings.SenderEmail}");
                
                var email = new MimeMessage();
                email.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
                email.To.Add(MailboxAddress.Parse(to));

                if (!string.IsNullOrEmpty(cc))
                {
                    email.Cc.Add(MailboxAddress.Parse(cc));
                }

                email.Subject = subject;

                var builder = new BodyBuilder();
                if (isHtml)
                {
                    builder.HtmlBody = body;
                }
                else
                {
                    builder.TextBody = body;
                }

                email.Body = builder.ToMessageBody();

                Console.WriteLine("Connecting to SMTP server...");
                _logger.LogInformation("Connecting to SMTP server...");
                using var smtp = new SmtpClient();
                
                // Determine SSL/TLS options
                SecureSocketOptions sslOption;
                if (_emailSettings.UseStartTls)
                {
                    sslOption = SecureSocketOptions.StartTls;
                    Console.WriteLine("Using STARTTLS");
                }
                else if (_emailSettings.EnableSsl)
                {
                    sslOption = SecureSocketOptions.SslOnConnect;
                    Console.WriteLine("Using SSL on connect");
                }
                else
                {
                    sslOption = SecureSocketOptions.None;
                    Console.WriteLine("Using no SSL");
                }
                
                try
                {
                    Console.WriteLine($"Connecting to {_emailSettings.SmtpServer}:{_emailSettings.SmtpPort} with {sslOption}");
                    await smtp.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.SmtpPort, sslOption);
                    Console.WriteLine("SMTP connection successful");
                    _logger.LogInformation("SMTP connection successful");
                }
                catch (Exception connectEx)
                {
                    Console.WriteLine($"SMTP connection failed: {connectEx.Message}");
                    Console.WriteLine($"Connection exception type: {connectEx.GetType().Name}");
                    if (connectEx.InnerException != null)
                    {
                        Console.WriteLine($"Inner connection exception: {connectEx.InnerException.Message}");
                    }
                    _logger.LogError(connectEx, "SMTP connection failed");
                    throw;
                }
                
                // Check if authentication is required
                if (_emailSettings.RequireAuthentication && smtp.AuthenticationMechanisms.Count > 0)
                {
                    Console.WriteLine("Authentication mechanisms available: " + string.Join(", ", smtp.AuthenticationMechanisms));
                    Console.WriteLine("Authenticating with SMTP server...");
                    _logger.LogInformation("Authenticating with SMTP server...");
                    try
                    {
                        await smtp.AuthenticateAsync(_emailSettings.SenderEmail, _emailSettings.SenderPassword);
                        Console.WriteLine("SMTP authentication successful");
                        _logger.LogInformation("SMTP authentication successful");
                    }
                    catch (Exception authEx)
                    {
                        Console.WriteLine($"SMTP authentication failed: {authEx.Message}");
                        Console.WriteLine($"Auth exception type: {authEx.GetType().Name}");
                        if (authEx.InnerException != null)
                        {
                            Console.WriteLine($"Inner auth exception: {authEx.InnerException.Message}");
                        }
                        _logger.LogError(authEx, "SMTP authentication failed");
                        throw;
                    }
                }
                else
                {
                    Console.WriteLine("No authentication required or no mechanisms available");
                }
                
                Console.WriteLine("Sending email...");
                _logger.LogInformation("Sending email...");
                try
                {
                    await smtp.SendAsync(email);
                    Console.WriteLine("Email sent successfully");
                    _logger.LogInformation("Email sent successfully");
                }
                catch (Exception sendEx)
                {
                    Console.WriteLine($"Email sending failed: {sendEx.Message}");
                    Console.WriteLine($"Send exception type: {sendEx.GetType().Name}");
                    if (sendEx.InnerException != null)
                    {
                        Console.WriteLine($"Inner send exception: {sendEx.InnerException.Message}");
                    }
                    _logger.LogError(sendEx, "Email sending failed");
                    throw;
                }
                
                Console.WriteLine("Disconnecting from SMTP server...");
                _logger.LogInformation("Disconnecting from SMTP server...");
                await smtp.DisconnectAsync(true);

                Console.WriteLine($"Email sent successfully to {to}");
                Console.WriteLine($"=== EMAIL DEBUG END ===");
                _logger.LogInformation($"Email sent successfully to {to}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== EMAIL ERROR ===");
                Console.WriteLine($"Error sending email to {to}: {ex.Message}");
                Console.WriteLine($"Exception type: {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                    Console.WriteLine($"Inner exception type: {ex.InnerException.GetType().Name}");
                }
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                Console.WriteLine($"=== EMAIL ERROR END ===");
                
                _logger.LogError(ex, $"Error sending email to {to}");
                _logger.LogError($"Exception details: {ex.Message}");
                if (ex.InnerException != null)
                {
                    _logger.LogError($"Inner exception: {ex.InnerException.Message}");
                }
                return false;
            }
        }

        private string GenerateContactUsEmailBody(ContactUs contactUs)
        {
            return $@"
                <html>
                <body>
                    <h2>New Contact Us Message</h2>
                    <p><strong>Name:</strong> {contactUs.Name}</p>
                    <p><strong>Email:</strong> {contactUs.Email}</p>
                    <p><strong>Phone:</strong> {contactUs.Number}</p>
                    <p><strong>Message:</strong></p>
                    <p>{contactUs.Message}</p>
                    <p><strong>Submitted on:</strong> {contactUs.CreatedDate:yyyy-MM-dd HH:mm:ss}</p>
                </body>
                </html>";
        }

        private string GenerateUserConfirmationEmailBody(ContactUs contactUs)
        {
            return $@"
                <html>
                <body>
                    <h2>Thank you for contacting us!</h2>
                    <p>Dear {contactUs.Name},</p>
                    <p>We have received your message and will get back to you as soon as possible.</p>
                    <p><strong>Your message:</strong></p>
                    <p>{contactUs.Message}</p>
                    <p>Best regards,<br/>Your Team</p>
                </body>
                </html>";
        }
    }
}
