using AuthService.Application.Abstractions;
using AuthService.Domain.EmailConfirmations;
using AuthService.Domain.Users;
using Common.Application.Abstractions;
using Common.Domain.Results;

namespace AuthService.Application.EmailConfirmations;

internal interface IEmailConfirmationIssuer
{
    Task<Result> IssueAsync(User user, CancellationToken cancellationToken);
}

internal sealed class EmailConfirmationIssuer(
    IEmailConfirmationTokenRepository tokenRepository,
    IEmailConfirmationTokenGenerator tokenGenerator,
    IConfirmationEmailSender confirmationEmailSender,
    IEmailQuota emailQuota,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IEmailConfirmationIssuer
{
    public async Task<Result> IssueAsync(User user, CancellationToken cancellationToken)
    {
        EmailQuotaReservation reservation = await emailQuota.TryReserveAsync(user.Email.Value, cancellationToken);

        if (!reservation.IsAllowed)
        {
            return Result.Failure(EmailQuotaErrors.For(reservation.Verdict));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;

        await InvalidateActiveTokensAsync(user.Id, utcNow, cancellationToken);

        GeneratedEmailConfirmationToken generated = tokenGenerator.Generate(utcNow);

        tokenRepository.Add(EmailConfirmationToken.Issue(new EmailConfirmationTokenDraft(
            user.Id,
            generated.TokenHash,
            utcNow,
            generated.ExpiresAtUtc)));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await DeliverAsync(
            new PendingDelivery(user.Email.Value, generated.RawToken, reservation), cancellationToken);
    }

    private async Task<Result> DeliverAsync(PendingDelivery delivery, CancellationToken cancellationToken)
    {
        if (await confirmationEmailSender.SendAsync(delivery.RecipientEmail, delivery.RawToken, cancellationToken))
        {
            return Result.Success();
        }

        await emailQuota.ReleaseAsync(delivery.Reservation, cancellationToken);

        return Result.Failure(EmailConfirmationErrors.DeliveryFailed);
    }

    private async Task InvalidateActiveTokensAsync(
        Guid userId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<EmailConfirmationToken> active =
            await tokenRepository.GetActiveByUserAsync(userId, cancellationToken);

        foreach (EmailConfirmationToken token in active)
        {
            token.Invalidate(utcNow);
        }
    }

    private sealed record PendingDelivery(
        string RecipientEmail,
        string RawToken,
        EmailQuotaReservation Reservation);
}
