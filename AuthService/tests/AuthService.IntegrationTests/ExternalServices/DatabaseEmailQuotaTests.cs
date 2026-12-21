using AuthService.Application.Abstractions;
using AuthService.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AuthService.IntegrationTests.ExternalServices;

[Collection(nameof(AuthServiceCollection))]
public sealed class DatabaseEmailQuotaTests(AuthServiceApiFactory factory)
{
    [Fact]
    public async Task ReleaseAsync_AfterAGrantedReservation_FreesTheSlot()
    {
        string recipient = ApiTestHelpers.UniqueEmail();
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IEmailQuota quota = scope.ServiceProvider.GetRequiredService<IEmailQuota>();

        EmailQuotaReservation reservation = await quota.TryReserveAsync(recipient, CancellationToken.None);
        await quota.ReleaseAsync(reservation, CancellationToken.None);

        (await CountDispatchesAsync(recipient)).Should().Be(0);
    }

    [Fact]
    public async Task ReleaseAsync_OnlyRemovesTheReleasedReservation()
    {
        string recipient = ApiTestHelpers.UniqueEmail();
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IEmailQuota quota = scope.ServiceProvider.GetRequiredService<IEmailQuota>();

        await quota.TryReserveAsync(recipient, CancellationToken.None);
        EmailQuotaReservation failed = await quota.TryReserveAsync(recipient, CancellationToken.None);
        await quota.ReleaseAsync(failed, CancellationToken.None);

        (await CountDispatchesAsync(recipient)).Should().Be(1);
    }

    private async Task<int> CountDispatchesAsync(string recipient)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        string recipientHash = SubjectHash.Of(recipient);

        return await context.Set<EmailDispatch>().CountAsync(entry => entry.RecipientHash == recipientHash);
    }
}
