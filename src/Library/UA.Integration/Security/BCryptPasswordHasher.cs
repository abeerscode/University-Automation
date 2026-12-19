using BCrypt.Net;
using UA.Facade.Interface.Integration;
using BCryptAlgorithm = BCrypt.Net.BCrypt;

namespace UA.Integration.Security;

/// <summary>bcrypt in enhanced mode: the SHA-384 step first lets every character of a long password count (ADR-0010).</summary>
internal sealed class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password) => BCryptAlgorithm.EnhancedHashPassword(password, WorkFactor, HashType.SHA384);

    public bool Verify(string password, string hash) => BCryptAlgorithm.EnhancedVerify(password, hash, HashType.SHA384);
}
