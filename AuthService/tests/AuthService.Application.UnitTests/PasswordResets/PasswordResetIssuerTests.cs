using AuthService.Application.Abstractions;
using AuthService.Application.PasswordResets;
using AuthService.Application.UnitTests.TestData;
using AuthService.Domain.PasswordResets;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AuthService.Application.UnitTests.PasswordResets;

public sealed class PasswordResetIssuerTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly EmailQuotaReservation Reservation = EmailQuotaReservation.Granted(Guid.CreateVersion7());

    private readonly IPasswordResetTokenRepository _tokenRepository =
        Substitute.For<IPasswordResetTokenRepository>();

    private readonly IPasswordResetTokenGenerator _tokenGenerator = Substitute.For<IPasswordResetTokenGenerator>();
    private readonly IPasswordResetEmailSender _emailSender = Substitute.For<IPasswordResetEmailSender>();
    private readonly IEmailQuota _emailQuota = Substitute.For<IEmailQuota>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly PasswordResetIssuer _issuer;

    public PasswordResetIssuerTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _tokenGenerator.Generate(Now).Returns(new GeneratedPasswordResetToken(
            "raw-token", "hashed-token", Now.AddHours(1)));
        _emailSender.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        _tokenRepository.GetActiveByUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        _emailQuota.TryReserveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Reservation);

        _issuer = new PasswordResetIssuer(
            _tokenRepository, _tokenGenerator, _emailSender, _emailQuota, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task IssueAsync_WhenDeliveryFails_ReturnsDeliveryFailedAndReleasesTheQuotaReservation()
    {
        _emailSender.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        Result result = await _issuer.IssueAsync(Factories.ActiveUser(), CancellationToken.None);

        result.Error.Should().Be(PasswordResetErrors.DeliveryFailed);
        await _emailQuota.Received(1).ReleaseAsync(Reservation, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IssueAsync_WhenDeliverySucceeds_KeepsTheQuotaReservation()
    {
        Result result = await _issuer.IssueAsync(Factories.ActiveUser(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _emailQuota.DidNotReceive().ReleaseAsync(
            Arg.Any<EmailQuotaReservation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IssueAsync_WhenTheRecipientQuotaIsExhausted_DoesNotSend()
    {
        _emailQuota.TryReserveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(EmailQuotaReservation.Denied(EmailQuotaVerdict.RecipientExhausted));

        Result result = await _issuer.IssueAsync(Factories.ActiveUser(), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _emailSender.DidNotReceive().SendAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
