namespace AuthService.Application.Abstractions;

public enum EmailQuotaVerdict
{
    Allowed = 0,
    RecipientExhausted = 1,
    GlobalExhausted = 2
}

public sealed record EmailQuotaReservation(EmailQuotaVerdict Verdict, Guid ReservationId)
{
    public bool IsAllowed => Verdict is EmailQuotaVerdict.Allowed;

    public static EmailQuotaReservation Granted(Guid reservationId) =>
        new(EmailQuotaVerdict.Allowed, reservationId);

    public static EmailQuotaReservation Denied(EmailQuotaVerdict verdict) => new(verdict, Guid.Empty);
}

public interface IEmailQuota
{
    Task<EmailQuotaReservation> TryReserveAsync(string recipientEmail, CancellationToken cancellationToken);

    Task ReleaseAsync(EmailQuotaReservation reservation, CancellationToken cancellationToken);
}
