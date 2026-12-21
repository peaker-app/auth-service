using AuthService.Infrastructure.ExternalServices;
using AuthService.Infrastructure.Maintenance;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AuthService.IntegrationTests.Configuration;

[Collection(nameof(AuthServiceCollection))]
public sealed class TimeSpanSettingsTests(AuthServiceApiFactory factory)
{
    private static readonly TimeSpan OneDay = TimeSpan.FromHours(24);

    [Fact]
    public void EmailConfirmationTokenLifetime_FromAppSettings_IsTwentyFourHoursNotTwentyFourDays()
    {
        TimeSpan lifetime = factory.Services.GetRequiredService<IOptions<EmailConfirmationOptions>>()
            .Value.TokenLifetime;

        lifetime.Should().Be(OneDay);
    }

    [Fact]
    public void DataRetentionInterval_FromAppSettings_RunsDailyNotEveryTwentyFourDays()
    {
        TimeSpan interval = factory.Services.GetRequiredService<IOptions<DataRetentionOptions>>()
            .Value.Interval;

        interval.Should().Be(OneDay);
    }
}
