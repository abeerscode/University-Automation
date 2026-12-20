using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UA.Facade.Interface.Integration;

namespace UA.Integration.Security;

internal sealed class VerificationTokenGenerator : IVerificationTokenGenerator
{
    private const int TokenBytes = 32;

    public string CreateLinkToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes));

    public string CreateCode() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);

    /// <summary>A fast hash is enough here: a token of 256 random bits cannot be found by trying.</summary>
    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
