using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace Branch.Infrastructure.Organization.OfflineCredentials.Verification;

/// <summary>
/// يحسب بصمة كلمة المرور بطريقة Argon2id البطيئة ويقارنها؛ تُحفظ الإعدادات مع كل بصمة، فيمكن رفعها لاحقاً.
/// </summary>
internal static class Argon2idPasswordHash
{
    // Above the minimum of OWASP (19 MiB and 2 passes). Measure again on the branch computer (TD-65).
    private const int MemoryKib = 46 * 1024;
    private const int Passes = 2;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int HeaderSize = 2 * sizeof(int);

    /// <summary>The settings, the salt and the hash, in this order.</summary>
    public static byte[] Create(string password)
    {
        var result = new byte[HeaderSize + SaltSize + HashSize];
        BinaryPrimitives.WriteInt32BigEndian(result, MemoryKib);
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(sizeof(int)), Passes);
        RandomNumberGenerator.Fill(result.AsSpan(HeaderSize, SaltSize));
        Calculate(password, MemoryKib, Passes, result.AsSpan(HeaderSize, SaltSize).ToArray()).CopyTo(result, HeaderSize + SaltSize);
        return result;
    }

    public static bool Matches(string password, ReadOnlySpan<byte> stored)
    {
        if (stored.Length != HeaderSize + SaltSize + HashSize)
            throw new CryptographicException("The stored password hash has an unknown form.");
        var actual = Calculate(password, BinaryPrimitives.ReadInt32BigEndian(stored),
            BinaryPrimitives.ReadInt32BigEndian(stored[sizeof(int)..]), stored.Slice(HeaderSize, SaltSize).ToArray());
        return CryptographicOperations.FixedTimeEquals(actual, stored[(HeaderSize + SaltSize)..]);
    }

    private static byte[] Calculate(string password, int memoryKib, int passes, byte[] salt)
    {
        var generator = new Argon2BytesGenerator();
        generator.Init(new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13).WithMemoryAsKB(memoryKib).WithIterations(passes).WithParallelism(1)
            .WithSalt(salt).Build());
        var input = Encoding.UTF8.GetBytes(password);
        var hash = new byte[HashSize];
        generator.GenerateBytes(input, hash);
        CryptographicOperations.ZeroMemory(input);
        return hash;
    }
}
