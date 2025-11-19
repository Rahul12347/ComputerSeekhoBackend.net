using DotNetRest.Models;
using DotNetRest.Service;
using Microsoft.AspNetCore.Mvc;
using MimeKit;

namespace DotNetRest.Controllers
{
    [ApiController]
    [Route("api/email")]
    [Produces("application/json")]
    public class EmailTestController : ControllerBase
    {
        private readonly IEmailService _emailService;
        private readonly ILogger<EmailTestController> _logger;

        public EmailTestController(IEmailService emailService, ILogger<EmailTestController> logger)
        {
            _emailService = emailService;
            _logger = logger;
        }

        [HttpPost("test")]
        public async Task<IActionResult> TestEmail([FromBody] TestEmailRequest request)
        {
            try
            {
                _logger.LogInformation($"Testing email to: {request.To}");
                var result = await _emailService.SendEmailAsync(
                    request.To, 
                    request.Subject, 
                    request.Body, 
                    request.IsHtml
                );

                if (result)
                {
                    return Ok(new { message = "Email sent successfully" });
                }
                else
                {
                    return BadRequest(new { message = "Failed to send email" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in test email endpoint");
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpGet("test-simple")]
        public async Task<IActionResult> TestSimpleEmail()
        {
            try
            {
                Console.WriteLine("=== TEST EMAIL ENDPOINT CALLED ===");
                Console.WriteLine("Testing simple email...");
                _logger.LogInformation("Testing simple email...");
                
                // Test with a different email first
                var result = await _emailService.SendEmailAsync(
                    "tiwarikirti727@gmail.com", 
                    "Test Email from API", 
                    "This is a test email from your API at " + DateTime.Now.ToString(), 
                    false
                );

                Console.WriteLine($"Email result: {result}");
                if (result)
                {
                    return Ok(new { message = "Test email sent successfully", success = true, timestamp = DateTime.Now });
                }
                else
                {
                    return BadRequest(new { message = "Failed to send test email", success = false, timestamp = DateTime.Now });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Test email exception: {ex.Message}");
                Console.WriteLine($"Exception stack trace: {ex.StackTrace}");
                _logger.LogError(ex, "Error in simple test email endpoint");
                return StatusCode(500, new { message = "Internal server error", error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("test-contact")]
        public async Task<IActionResult> TestContactEmail()
        {
            try
            {
                Console.WriteLine("=== TEST CONTACT EMAIL ENDPOINT CALLED ===");
                var testContact = new ContactUs
                {
                    Name = "Test User",
                    Email = "tiwarikirti727@gmail.com",
                    Number = "1234567890",
                    Message = "This is a test contact message"
                };

                var result = await _emailService.SendContactUsEmailAsync(testContact);
                Console.WriteLine($"Contact email result: {result}");

                if (result)
                {
                    return Ok(new { message = "Contact email sent successfully", success = true, timestamp = DateTime.Now });
                }
                else
                {
                    return BadRequest(new { message = "Failed to send contact email", success = false, timestamp = DateTime.Now });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Contact email exception: {ex.Message}");
                Console.WriteLine($"Exception stack trace: {ex.StackTrace}");
                return StatusCode(500, new { message = "Internal server error", error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("test-settings")]
        public IActionResult TestEmailSettings()
        {
            try
            {
                Console.WriteLine("=== TESTING EMAIL SETTINGS ===");
                var emailService = HttpContext.RequestServices.GetService<IEmailService>();
                if (emailService == null)
                {
                    Console.WriteLine("ERROR: Email service is null");
                    return BadRequest(new { message = "Email service not found", error = "Service not registered" });
                }

                // Get the email settings from configuration
                var configuration = HttpContext.RequestServices.GetService<IConfiguration>();
                var smtpServer = configuration["EmailSettings:SmtpServer"];
                var smtpPort = configuration["EmailSettings:SmtpPort"];
                var senderEmail = configuration["EmailSettings:SenderEmail"];
                var senderPassword = configuration["EmailSettings:SenderPassword"];
                var adminEmail = configuration["EmailSettings:AdminEmail"];

                Console.WriteLine($"SMTP Server: {smtpServer}");
                Console.WriteLine($"SMTP Port: {smtpPort}");
                Console.WriteLine($"Sender Email: {senderEmail}");
                Console.WriteLine($"Sender Password: {senderPassword}");
                Console.WriteLine($"Admin Email: {adminEmail}");

                return Ok(new { 
                    message = "Email service is working", 
                    success = true, 
                    timestamp = DateTime.Now,
                    settings = new {
                        smtpServer,
                        smtpPort,
                        senderEmail,
                        senderPassword = senderPassword?.Length > 0 ? "***" : "EMPTY",
                        adminEmail
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Settings test exception: {ex.Message}");
                return StatusCode(500, new { message = "Error testing settings", error = ex.Message });
            }
        }

        [HttpGet("test-connection")]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                Console.WriteLine("=== TESTING SMTP CONNECTION ===");
                
                // Test basic SMTP connection without authentication
                using var smtp = new MailKit.Net.Smtp.SmtpClient();
                
                Console.WriteLine("Attempting to connect to smtp.gmail.com:587...");
                await smtp.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                Console.WriteLine("SMTP connection successful!");
                
                await smtp.DisconnectAsync(true);
                Console.WriteLine("SMTP disconnection successful!");
                
                return Ok(new { 
                    message = "SMTP connection test successful", 
                    success = true, 
                    timestamp = DateTime.Now 
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SMTP connection test failed: {ex.Message}");
                return StatusCode(500, new { 
                    message = "SMTP connection test failed", 
                    error = ex.Message,
                    timestamp = DateTime.Now 
                });
            }
        }

        [HttpGet("test-step-by-step")]
        public async Task<IActionResult> TestStepByStep()
        {
            try
            {
                Console.WriteLine("=== STEP BY STEP EMAIL TEST ===");
                var results = new List<string>();
                
                // Step 1: Test basic connection
                try
                {
                    Console.WriteLine("Step 1: Testing basic SMTP connection...");
                    using var smtp = new MailKit.Net.Smtp.SmtpClient();
                    await smtp.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                    results.Add("✓ Basic SMTP connection successful");
                    Console.WriteLine("✓ Basic SMTP connection successful");
                    
                    // Step 2: Check authentication mechanisms
                    Console.WriteLine("Step 2: Checking authentication mechanisms...");
                    var authMechanisms = smtp.AuthenticationMechanisms.ToList();
                    results.Add($"✓ Authentication mechanisms: {string.Join(", ", authMechanisms)}");
                    Console.WriteLine($"✓ Authentication mechanisms: {string.Join(", ", authMechanisms)}");
                    
                    // Step 3: Test authentication
                    Console.WriteLine("Step 3: Testing authentication...");
                    var configuration = HttpContext.RequestServices.GetService<IConfiguration>();
                    var senderEmail = configuration["EmailSettings:SenderEmail"];
                    var senderPassword = configuration["EmailSettings:SenderPassword"];
                    
                    Console.WriteLine($"Attempting to authenticate with: {senderEmail}");
                    await smtp.AuthenticateAsync(senderEmail, senderPassword);
                    results.Add("✓ Authentication successful");
                    Console.WriteLine("✓ Authentication successful");
                    
                    // Step 4: Test email creation
                    Console.WriteLine("Step 4: Testing email creation...");
                    var email = new MimeMessage();
                    email.From.Add(new MailboxAddress("Test", senderEmail));
                    email.To.Add(MailboxAddress.Parse("tiwarikirti727@gmail.com"));
                    email.Subject = "Test Email";
                    email.Body = new TextPart("plain") { Text = "This is a test email" };
                    results.Add("✓ Email creation successful");
                    Console.WriteLine("✓ Email creation successful");
                    
                    // Step 5: Test sending (but don't actually send)
                    Console.WriteLine("Step 5: Testing email preparation...");
                    // We'll just verify the email is properly formatted
                    if (email.From.Count > 0 && email.To.Count > 0 && !string.IsNullOrEmpty(email.Subject))
                    {
                        results.Add("✓ Email preparation successful");
                        Console.WriteLine("✓ Email preparation successful");
                    }
                    else
                    {
                        results.Add("✗ Email preparation failed");
                        Console.WriteLine("✗ Email preparation failed");
                    }
                    
                    await smtp.DisconnectAsync(true);
                    results.Add("✓ SMTP disconnection successful");
                    Console.WriteLine("✓ SMTP disconnection successful");
                }
                catch (Exception ex)
                {
                    results.Add($"✗ Step failed: {ex.Message}");
                    Console.WriteLine($"✗ Step failed: {ex.Message}");
                    Console.WriteLine($"Exception type: {ex.GetType().Name}");
                    if (ex.InnerException != null)
                    {
                        results.Add($"✗ Inner exception: {ex.InnerException.Message}");
                        Console.WriteLine($"✗ Inner exception: {ex.InnerException.Message}");
                    }
                }
                
                Console.WriteLine("=== STEP BY STEP TEST COMPLETE ===");
                return Ok(new { 
                    message = "Step by step email test completed", 
                    success = results.All(r => r.StartsWith("✓")),
                    results = results,
                    timestamp = DateTime.Now 
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Step by step test exception: {ex.Message}");
                return StatusCode(500, new { 
                    message = "Step by step test failed", 
                    error = ex.Message,
                    timestamp = DateTime.Now 
                });
            }
        }

        [HttpGet("test-gmail-specific")]
        public async Task<IActionResult> TestGmailSpecific()
        {
            try
            {
                Console.WriteLine("=== GMAIL SPECIFIC TEST ===");
                var results = new List<string>();
                
                // Test Gmail-specific settings
                var configuration = HttpContext.RequestServices.GetService<IConfiguration>();
                var smtpServer = configuration["EmailSettings:SmtpServer"];
                var smtpPort = configuration["EmailSettings:SmtpPort"];
                var senderEmail = configuration["EmailSettings:SenderEmail"];
                var senderPassword = configuration["EmailSettings:SenderPassword"];
                
                results.Add($"SMTP Server: {smtpServer}");
                results.Add($"SMTP Port: {smtpPort}");
                results.Add($"Sender Email: {senderEmail}");
                results.Add($"Password Length: {senderPassword?.Length ?? 0}");
                results.Add($"Password: {senderPassword}");
                
                // Test if it's a valid Gmail app password format
                if (senderPassword?.Length == 16 && senderPassword.Contains(" "))
                {
                    results.Add("✓ Password format looks like Gmail app password");
                }
                else
                {
                    results.Add("⚠ Password format doesn't match typical Gmail app password");
                }
                
                // Test connection with different SSL options
                var sslOptions = new[] { 
                    MailKit.Security.SecureSocketOptions.StartTls,
                    MailKit.Security.SecureSocketOptions.SslOnConnect,
                    MailKit.Security.SecureSocketOptions.None
                };
                
                foreach (var sslOption in sslOptions)
                {
                    try
                    {
                        using var smtp = new MailKit.Net.Smtp.SmtpClient();
                        await smtp.ConnectAsync(smtpServer, int.Parse(smtpPort), sslOption);
                        results.Add($"✓ Connection successful with {sslOption}");
                        await smtp.DisconnectAsync(true);
                        break; // If one works, we don't need to test others
                    }
                    catch (Exception ex)
                    {
                        results.Add($"✗ Connection failed with {sslOption}: {ex.Message}");
                    }
                }
                
                Console.WriteLine("=== GMAIL SPECIFIC TEST COMPLETE ===");
                return Ok(new { 
                    message = "Gmail specific test completed", 
                    success = true,
                    results = results,
                    timestamp = DateTime.Now 
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Gmail specific test exception: {ex.Message}");
                return StatusCode(500, new { 
                    message = "Gmail specific test failed", 
                    error = ex.Message,
                    timestamp = DateTime.Now 
                });
            }
        }
    }

    public class TestEmailRequest
    {
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsHtml { get; set; } = false;
    }
}
