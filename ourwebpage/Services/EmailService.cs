using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace ourwebpage.Services
{
    // Sends plain text e-mails over SMTP.
    // The settings come from Web.config + Mail.secret.config (not in git).
    public class EmailService
    {
        public void Send(string to, string subject, string body)
        {
            var host = ConfigurationManager.AppSettings["SmtpHost"];
            var port = ConfigurationManager.AppSettings["SmtpPort"];
            var user = ConfigurationManager.AppSettings["SmtpUser"];
            var password = ConfigurationManager.AppSettings["SmtpPassword"];

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(port)
                || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("E-mail settings are missing. Check Mail.secret.config.");
            }

            using (var mail = new MailMessage())
            using (var client = new SmtpClient(host, int.Parse(port)))
            {
                mail.From = new MailAddress(user, "SpaceHomy");
                mail.To.Add(new MailAddress(to));
                mail.Subject = subject.Replace("\r", " ").Replace("\n", " ");
                mail.Body = body;
                mail.SubjectEncoding = Encoding.UTF8;
                mail.BodyEncoding = Encoding.UTF8;

                client.EnableSsl = true;
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(user, password);
                client.Timeout = 20000;
                client.Send(mail);
            }
        }
    }
}
