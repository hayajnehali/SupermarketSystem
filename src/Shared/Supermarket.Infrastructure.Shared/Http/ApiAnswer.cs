using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Supermarket.Infrastructure.Shared.Http;

/// <summary>The data of a successful call, or the failure of a call that did not succeed.</summary>
public sealed record ApiAnswer<T>(T? Data, ApiFailure? Failure) where T : class
{
    [MemberNotNullWhen(true, nameof(Data))]
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool IsSuccess => Failure is null;
}

/// <summary>
/// Why a call failed. Without a status, no answer arrived. The code comes from the error envelope and is missing when
/// something else answered, such as a proxy.
/// </summary>
public sealed record ApiFailure(HttpStatusCode? Status, string? Code);
