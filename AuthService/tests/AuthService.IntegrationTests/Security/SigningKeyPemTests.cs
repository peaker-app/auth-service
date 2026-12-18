using System.Security.Cryptography;
using AuthService.Infrastructure.Security;
using FluentAssertions;
using Xunit;

namespace AuthService.IntegrationTests.Security;

public sealed class SigningKeyPemTests
{
    [Fact]
    public void IsReadableOrAbsent_WithAMultiLinePem_IsReadable()
    {
        SigningKeyPem.IsReadableOrAbsent(CreatePrivateKeyPem()).Should().BeTrue();
    }

    [Fact]
    public void IsReadableOrAbsent_WithTheKeyOnOneLineAndEscapedNewLines_IsReadable()
    {
        SigningKeyPem.IsReadableOrAbsent(CreatePrivateKeyPem().ReplaceLineEndings(@"\n")).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsReadableOrAbsent_WithoutAKey_IsAcceptedBecauseDevelopmentGeneratesOne(string? privateKeyPem)
    {
        SigningKeyPem.IsReadableOrAbsent(privateKeyPem).Should().BeTrue();
    }

    [Theory]
    [InlineData("/run/secrets/auth-signing.pem")]
    [InlineData("-----BEGIN PRIVATE KEY-----\nnot a key\n-----END PRIVATE KEY-----")]
    public void IsReadableOrAbsent_WithAPathOrABrokenKey_IsNotReadable(string privateKeyPem)
    {
        SigningKeyPem.IsReadableOrAbsent(privateKeyPem).Should().BeFalse();
    }

    private static string CreatePrivateKeyPem()
    {
        using RSA rsa = RSA.Create(2048);

        return rsa.ExportPkcs8PrivateKeyPem();
    }
}
