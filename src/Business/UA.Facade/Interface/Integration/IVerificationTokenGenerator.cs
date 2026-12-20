namespace UA.Facade.Interface.Integration;

/// <summary>Makes the secrets of reset links and one-time codes. Only a hash is stored.</summary>
public interface IVerificationTokenGenerator
{
    /// <summary>A random secret that cannot be guessed and is safe in a URL.</summary>
    string CreateLinkToken();

    /// <summary>
    /// A random number of 6 digits that a person can type. It has too few values for <see cref="Hash"/>: store it with
    /// <see cref="IPasswordHasher"/>.
    /// </summary>
    string CreateCode();

    /// <summary>The same token always gives the same hash, so that it can be looked up.</summary>
    string Hash(string token);
}
