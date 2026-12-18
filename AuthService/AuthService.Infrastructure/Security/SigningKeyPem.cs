using System.Security.Cryptography;

namespace AuthService.Infrastructure.Security;

internal static class SigningKeyPem
{
    private const string EscapedNewLine = @"\n";

    public static string Normalize(string privateKeyPem) =>
        privateKeyPem.Replace(EscapedNewLine, "\n", StringComparison.Ordinal);

    public static bool IsReadableOrAbsent(string? privateKeyPem)
    {
        if (string.IsNullOrWhiteSpace(privateKeyPem))
        {
            return true;
        }

        using RSA rsa = RSA.Create();

        try
        {
            rsa.ImportFromPem(Normalize(privateKeyPem));

            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            return false;
        }
    }
}
