using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace Branch.Infrastructure.Organization.OfflineCredentials.Verification;

/// <summary>
/// يشفّر البيانات ويوقّعها بمفتاحين يحفظهما هذا الجهاز ولا يمكن تصديرهما؛ يحفظهما Windows، أو شريحة TPM عند اختيارها (TD-65).
/// </summary>
/// <remarks>
/// Form: version, encrypted data key, nonce, tag, encrypted data, signature. Every record has its own data key, so a
/// nonce is never used twice with one key. The signature is needed too, because anyone can encrypt with a public key.
/// </remarks>
[SupportedOSPlatform("windows")]
internal sealed class ComputerKeyProtection : IDisposable
{
    private const byte Version = 1;
    private const int KeySize = 256;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int SignatureSize = 64;
    private const int DataOffset = 1 + KeySize + NonceSize + TagSize;

    private readonly RSACng _encryption;
    private readonly ECDsaCng _signing;
    // The documentation does not promise that one key object can be used by parallel requests.
    private readonly Lock _gate = new();

    /// <summary>Opens the keys, or makes them the first time. Throws CryptographicException when the chosen place cannot be used; it never tries the other one.</summary>
    public ComputerKeyProtection(OfflineKeyStorage storage, string keyName)
    {
        var provider = storage switch
        {
            OfflineKeyStorage.Windows => CngProvider.MicrosoftSoftwareKeyStorageProvider,
            OfflineKeyStorage.Tpm => CngProvider.MicrosoftPlatformCryptoProvider,
            _ => throw new ArgumentOutOfRangeException(nameof(storage))
        };
        _encryption = new RSACng(OpenOrCreate(provider, keyName + ".Encryption", CngAlgorithm.Rsa, CngKeyUsages.Decryption, KeySize * 8));
        _signing = new ECDsaCng(OpenOrCreate(provider, keyName + ".Signing", CngAlgorithm.ECDsaP256, CngKeyUsages.Signing, keyBits: null));
    }

    public byte[] Protect(ReadOnlySpan<byte> data, byte[] boundTo)
    {
        var result = new byte[DataOffset + data.Length + SignatureSize];
        result[0] = Version;
        var dataKey = RandomNumberGenerator.GetBytes(32);
        try
        {
            RandomNumberGenerator.Fill(result.AsSpan(1 + KeySize, NonceSize));
            using (var aes = new AesGcm(dataKey, TagSize))
                aes.Encrypt(result.AsSpan(1 + KeySize, NonceSize), data, result.AsSpan(DataOffset, data.Length),
                    result.AsSpan(1 + KeySize + NonceSize, TagSize), boundTo);
            lock (_gate)
            {
                _encryption.Encrypt(dataKey, RSAEncryptionPadding.OaepSHA256).CopyTo(result, 1);
                _signing.SignData(SignedPart(result, boundTo), HashAlgorithmName.SHA256).CopyTo(result, result.Length - SignatureSize);
            }
            return result;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    /// <summary>Throws CryptographicException when the data was changed, is bound to something else, or has another key.</summary>
    public byte[] Unprotect(byte[] protectedData, byte[] boundTo)
    {
        if (protectedData.Length <= DataOffset + SignatureSize || protectedData[0] != Version)
            throw new CryptographicException("The protected data has an unknown form.");
        byte[] dataKey;
        lock (_gate)
        {
            if (!_signing.VerifyData(SignedPart(protectedData, boundTo), protectedData.AsSpan(protectedData.Length - SignatureSize).ToArray(), HashAlgorithmName.SHA256))
                throw new CryptographicException("The signature of the protected data is not valid.");
            dataKey = _encryption.Decrypt(protectedData.AsSpan(1, KeySize).ToArray(), RSAEncryptionPadding.OaepSHA256);
        }
        try
        {
            var data = new byte[protectedData.Length - DataOffset - SignatureSize];
            using var aes = new AesGcm(dataKey, TagSize);
            aes.Decrypt(protectedData.AsSpan(1 + KeySize, NonceSize), protectedData.AsSpan(DataOffset, data.Length),
                protectedData.AsSpan(1 + KeySize + NonceSize, TagSize), data, boundTo);
            return data;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    public void Dispose()
    {
        _encryption.Dispose();
        _signing.Dispose();
    }

    private static byte[] SignedPart(byte[] protectedData, byte[] boundTo)
        => [.. boundTo, .. protectedData.AsSpan(0, protectedData.Length - SignatureSize)];

    private static CngKey OpenOrCreate(CngProvider provider, string name, CngAlgorithm algorithm, CngKeyUsages usage, int? keyBits)
    {
        if (CngKey.Exists(name, provider))
            return CngKey.Open(name, provider);
        var parameters = new CngKeyCreationParameters { Provider = provider, KeyUsage = usage, ExportPolicy = CngExportPolicies.None };
        if (keyBits is { } bits)
            parameters.Parameters.Add(new CngProperty("Length", BitConverter.GetBytes(bits), CngPropertyOptions.None));
        return CngKey.Create(algorithm, name, parameters);
    }
}
