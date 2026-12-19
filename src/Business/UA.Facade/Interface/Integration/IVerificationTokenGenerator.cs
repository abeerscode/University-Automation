namespace UA.Facade.Interface.Integration;

/// <summary>Makes the secrets of reset links. Only the hash is stored.</summary>
public interface IVerificationTokenGenerator
{
    /// <summary>A random secret that cannot be guessed and is safe in a URL.</summary>
    string CreateLinkToken();

    /// <summary>The same token always gives the same hash, so that it can be looked up.</summary>
    string Hash(string token);
}
