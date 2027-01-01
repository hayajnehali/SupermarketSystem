using System.Security.Cryptography;
using System.Text;
using Branch.Application.Organization.OfflineCredentials.Verification;
using Branch.Domain.Organization.OfflineCredentials;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Branch.Infrastructure.Organization.OfflineCredentials.Verification;

/// <summary>
/// يجمع حساب البصمة وحمايتها بمفتاحَي الجهاز؛ إذا تعذر استخدام المكان المختار للمفتاحين يبقى الدخول دون إنترنت مغلقاً، ولا ينتقل إلى مكان آخر (TD-65).
/// </summary>
internal sealed class OfflinePasswordVerifier(IOptions<OfflineSignInOptions> options, ILogger<OfflinePasswordVerifier> logger)
    : IOfflinePasswordVerifier, IDisposable
{
    private static readonly OfflineCredentialBinding Nobody = new(Guid.Empty, Guid.Empty, string.Empty, DateTime.UnixEpoch, DateTime.UnixEpoch);

    private readonly Lock _gate = new();
    private ComputerKeyProtection? _protection;
    private byte[]? _nobodyVerifier;

    public bool IsAvailable => FindProtection() is not null;

    public byte[]? Protect(string password, OfflineCredentialBinding binding)
    {
        if (!OperatingSystem.IsWindows() || FindProtection() is not { } protection)
            return null;
        var hash = Argon2idPasswordHash.Create(password);
        try
        {
            return protection.Protect(hash, ToBytes(binding));
        }
        catch (CryptographicException exception)
        {
            logger.LogError(exception, "The data for an offline sign-in could not be protected. The employee needs Central for the next sign-in.");
            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    public OfflinePasswordCheck Check(string password, byte[] protectedVerifier, OfflineCredentialBinding binding)
    {
        if (!OperatingSystem.IsWindows() || FindProtection() is not { } protection)
            return OfflinePasswordCheck.Unreadable;
        try
        {
            var hash = protection.Unprotect(protectedVerifier, ToBytes(binding));
            var matches = Argon2idPasswordHash.Matches(password, hash);
            CryptographicOperations.ZeroMemory(hash);
            return matches ? OfflinePasswordCheck.Matches : OfflinePasswordCheck.DoesNotMatch;
        }
        catch (CryptographicException exception)
        {
            logger.LogError(exception, "The offline sign-in data of employee {EmployeeId} could not be read. It was changed, or made with another key.", binding.EmployeeId);
            return OfflinePasswordCheck.Unreadable;
        }
    }

    public void CheckNobody(string password)
    {
        _nobodyVerifier ??= Protect(Guid.NewGuid().ToString(), Nobody);
        if (_nobodyVerifier is not null)
            Check(password, _nobodyVerifier, Nobody);
    }

    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
            _protection?.Dispose();
    }

    /// <summary>Tries again with the next request after a failure, because the key storage can be busy for a moment.</summary>
    private ComputerKeyProtection? FindProtection()
    {
        if (!options.Value.Enabled || !OperatingSystem.IsWindows())
            return null;
        lock (_gate)
        {
            try
            {
                if (_protection is not null)
                    return _protection;
                _protection = new ComputerKeyProtection(options.Value.KeyStorage, options.Value.KeyName);
                if (options.Value.KeyStorage == OfflineKeyStorage.Windows)
                    logger.LogWarning("Windows keeps the keys of the offline sign-in, not a TPM. Decide about the TPM before the first real sale (TD-65).");
                return _protection;
            }
            catch (CryptographicException exception)
            {
                logger.LogError(exception, "Offline sign-in is turned on, but the key storage {KeyStorage} of this computer cannot be used. It stays closed.", options.Value.KeyStorage);
                return null;
            }
        }
    }

    // The order and the sizes are fixed, and only the last part varies in length, so two bindings never give the same bytes.
    private static byte[] ToBytes(OfflineCredentialBinding binding)
        => [.. binding.BranchId.ToByteArray(), .. binding.EmployeeId.ToByteArray(),
            .. BitConverter.GetBytes(binding.CentralCheckedAtUtc.Ticks), .. BitConverter.GetBytes(binding.VerifiedAtUtc.Ticks),
            .. Encoding.UTF8.GetBytes(binding.UserName)];
}
