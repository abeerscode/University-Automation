namespace UA.Facade.Interface.Integration;

/// <summary>Encrypts single values of personal data for the database, such as the NID number (NFR-PRV-02).</summary>
public interface IPersonalDataCipher
{
    /// <param name="value">The text to hide.</param>
    /// <param name="owner">The row the value belongs to, for example "stu.Student:25101001". A copy in another row cannot be read.</param>
    byte[] Encrypt(string value, string owner);

    /// <param name="encrypted">A result of <see cref="Encrypt"/>.</param>
    /// <param name="owner">The same row as at the encryption.</param>
    string Decrypt(byte[] encrypted, string owner);
}
