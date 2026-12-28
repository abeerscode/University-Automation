using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;

namespace UA.Integration.Security;

/// <summary>AES-256-GCM. A value is: key version (1 byte), nonce (12), encrypted text, tag (16), as STU1 describes it (NFR-PRV-02).</summary>
internal sealed class PersonalDataCipher(IOptions<PersonalDataOptions> options) : IPersonalDataCipher
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int TextStart = 1 + NonceSize;

    private readonly byte[] _key = Convert.FromBase64String(options.Value.Key!);
    private readonly byte _keyVersion = options.Value.KeyVersion;

    public byte[] Encrypt(string value, string owner)
    {
        var text = Encoding.UTF8.GetBytes(value);
        var result = new byte[TextStart + text.Length + TagSize];
        result[0] = _keyVersion;
        RandomNumberGenerator.Fill(result.AsSpan(1, NonceSize));
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(result.AsSpan(1, NonceSize), text, result.AsSpan(TextStart, text.Length), result.AsSpan(^TagSize..), Encoding.UTF8.GetBytes(owner));
        return result;
    }

    public string Decrypt(byte[] encrypted, string owner)
    {
        if (encrypted.Length < TextStart + TagSize)
            throw new InvalidDataException("The encrypted value is damaged.");
        if (encrypted[0] != _keyVersion)
            throw new InvalidOperationException($"The value was encrypted with key version {encrypted[0]}, but PersonalData__KeyVersion is {_keyVersion}.");

        var text = new byte[encrypted.Length - TextStart - TagSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(encrypted.AsSpan(1, NonceSize), encrypted.AsSpan(TextStart, text.Length), encrypted.AsSpan(^TagSize..), text, Encoding.UTF8.GetBytes(owner));
        return Encoding.UTF8.GetString(text);
    }
}
