using AuthService.Infrastructure.ExternalServices;
using FluentAssertions;
using MimeKit;
using Xunit;

namespace AuthService.IntegrationTests.ExternalServices;

public sealed class ConfirmationEmailContentTests
{
    private const string Recipient = "hiker@peaker.io";
    private const string RawToken = "raw-token";

    [Fact]
    public void ToMimeMessage_AddressesTheMessageWithTheConfiguredSender()
    {
        using MimeMessage message = ConfirmationEmailContent.ToMimeMessage(Options(), Recipient, RawToken);

        message.From.Mailboxes.Single().Name.Should().Be("Peaker");
        message.From.Mailboxes.Single().Address.Should().Be("no-reply@peaker.io");
        message.To.Mailboxes.Single().Address.Should().Be(Recipient);
        message.Subject.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ToMimeMessage_PutsTheConfirmationLinkInBothBodies()
    {
        using MimeMessage message = ConfirmationEmailContent.ToMimeMessage(Options(), Recipient, RawToken);

        message.HtmlBody.Should().Contain(RawToken);
        message.TextBody.Should().Contain(RawToken);
    }

    [Fact]
    public void For_EscapesTheTokenInTheLink()
    {
        ConfirmationEmailContent content = ConfirmationEmailContent.For(Options(), "a+b/c=");

        content.Html.Should().Contain("a%2Bb%2Fc%3D").And.NotContain("a+b/c=");
        content.Text.Should().Contain("a%2Bb%2Fc%3D");
    }

    [Fact]
    public void For_AnnouncesTheConfiguredTokenLifetime()
    {
        ConfirmationEmailContent content = ConfirmationEmailContent.For(Options(), RawToken);

        content.Text.Should().Contain("24 horas");
    }

    [Fact]
    public void For_OneHourLifetime_AnnouncesTheHourInSingular()
    {
        ConfirmationEmailContent content = ConfirmationEmailContent.For(Options(TimeSpan.FromHours(1)), RawToken);

        content.Text.Should().Contain("caduca en 1 hora y");
        content.Html.Should().Contain("caduca en 1 hora y");
    }

    [Fact]
    public void For_SeveralHoursLifetime_AnnouncesTheHoursInPlural()
    {
        ConfirmationEmailContent content = ConfirmationEmailContent.For(Options(TimeSpan.FromHours(2)), RawToken);

        content.Text.Should().Contain("caduca en 2 horas y");
        content.Html.Should().Contain("caduca en 2 horas y");
    }

    private static EmailConfirmationOptions Options() => Options(TimeSpan.FromHours(24));

    private static EmailConfirmationOptions Options(TimeSpan tokenLifetime) => new()
    {
        FromAddress = "no-reply@peaker.io",
        FromName = "Peaker",
        ConfirmationLinkTemplate = "https://peaker.io/confirm-email?token={token}",
        TokenLifetime = tokenLifetime
    };
}
