using System.Security.Cryptography;
using System.Text;

namespace LeadAnalytics.Application.Abstractions.Security;

public static class SecretComparer
{
    public static bool FixedTimeEquals(string? expected, string? actual)
    {
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);

        return expectedBytes.Length == actualBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    public static string Fingerprint(string? secret)
    {
        if (string.IsNullOrEmpty(secret))
            return "empty";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hash)[..12];
    }
}
