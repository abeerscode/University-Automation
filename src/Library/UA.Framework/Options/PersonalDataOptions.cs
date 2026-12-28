namespace UA.Framework.Options;

/// <summary>
/// The key that encrypts the NID and birth registration numbers (NFR-PRV-02). Set it through environment variables
/// (<c>PersonalData__Key</c>, <c>PersonalData__KeyVersion</c>), and keep a copy apart from the backups.
/// </summary>
public sealed class PersonalDataOptions
{
    public const string SectionName = "PersonalData";

    /// <summary>32 random bytes in Base64. Without this key the numbers cannot be read again. In development a key is made when none is set.</summary>
    public string? Key { get; set; }

    /// <summary>Stored with every number, so that it is known which key can read it.</summary>
    public byte KeyVersion { get; set; } = 1;
}
