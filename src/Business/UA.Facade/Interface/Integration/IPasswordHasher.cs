namespace UA.Facade.Interface.Integration;

/// <summary>Turns passwords into salted hashes of a slow algorithm (NFR-SEC-02, ADR-0010).</summary>
public interface IPasswordHasher
{
    /// <summary>Returns a hash that holds its own salt and cost. Two calls never give the same hash.</summary>
    string Hash(string password);

    bool Verify(string password, string hash);
}
