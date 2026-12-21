using System.Globalization;
using System.Net;
using MimeKit;

namespace AuthService.Infrastructure.ExternalServices;

internal sealed record ConfirmationEmailContent(string Subject, string Html, string Text)
{
    private const string ConfirmationSubject = "Confirma tu correo en Peaker";
    private const string SingularHourUnit = "hora";
    private const string PluralHourUnit = "horas";

    public static ConfirmationEmailContent For(EmailConfirmationOptions options, string rawToken)
    {
        string url = options.BuildConfirmationUri(rawToken).AbsoluteUri;
        string lifetime = DescribeLifetime(options.TokenLifetime);

        return new ConfirmationEmailContent(ConfirmationSubject, BuildHtml(url, lifetime), BuildText(url, lifetime));
    }

    public static MimeMessage ToMimeMessage(
        EmailConfirmationOptions options,
        string recipientEmail,
        string rawToken)
    {
        ConfirmationEmailContent content = For(options, rawToken);

        MimeMessage message = new() { Subject = content.Subject };
        message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        message.To.Add(MailboxAddress.Parse(recipientEmail));
        message.Body = new BodyBuilder { HtmlBody = content.Html, TextBody = content.Text }.ToMessageBody();

        return message;
    }

    private static string DescribeLifetime(TimeSpan lifetime)
    {
        int hours = (int)Math.Round(lifetime.TotalHours);
        string unit = hours == 1 ? SingularHourUnit : PluralHourUnit;

        return string.Create(CultureInfo.InvariantCulture, $"{hours} {unit}");
    }

    private static string BuildHtml(string confirmationUrl, string lifetime) =>
        $"""
         <p>¡Bienvenido a Peaker!</p>
         <p>Confirma tu dirección de correo para poder registrar tus ascensiones:</p>
         <p><a href="{WebUtility.HtmlEncode(confirmationUrl)}">Confirmar mi correo</a></p>
         <p>El enlace caduca en {lifetime} y solo puede usarse una vez.</p>
         """;

    private static string BuildText(string confirmationUrl, string lifetime) =>
        $"""
         ¡Bienvenido a Peaker!

         Confirma tu dirección de correo para poder registrar tus ascensiones:
         {confirmationUrl}

         El enlace caduca en {lifetime} y solo puede usarse una vez.
         """;
}
