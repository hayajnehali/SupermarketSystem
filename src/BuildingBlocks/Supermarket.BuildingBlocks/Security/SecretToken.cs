using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Supermarket.BuildingBlocks.Security;

/// <summary>
/// ينشئ الأسرار العشوائية (مفتاح الفرع واعتماد الجهاز ورمز التفعيل) ويحسب بصمتها؛ لا يُحفظ السر نفسه، بل بصمته فقط.
/// </summary>
public static class SecretToken
{
    // Without the characters that people confuse when they read or type them.
    private const string CodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 10;
    private const int KeyBytes = 32;

    /// <summary>A key with 256 random bits, for machines.</summary>
    public static string NewKey() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(KeyBytes));

    /// <summary>A short code that a person types, such as ABCDE-23456. It needs a short life, because it is weaker than a key.</summary>
    public static string NewCode()
        => RandomNumberGenerator.GetString(CodeCharacters, CodeLength).Insert(CodeLength / 2, "-");

    /// <summary>The code as it was issued, whatever the case and separators that were typed.</summary>
    public static string NormalizeCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var characters = string.Concat(code.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();
        return characters.Length == CodeLength ? characters.Insert(CodeLength / 2, "-") : characters;
    }

    /// <summary>The SHA-256 hash in hexadecimal. A fast hash is enough, because these secrets are random.</summary>
    public static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
