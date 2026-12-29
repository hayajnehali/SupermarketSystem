namespace Supermarket.Contracts.Integration.BranchReferenceData;

/// <summary>
/// صفحة من السجلات التي تغيّرت في المركز بعد آخر رقم وصل إلى الفرع؛ كل سجل يأتي كاملاً، فاستلامه مرتين لا يضر.
/// </summary>
/// <param name="BranchId">The branch of the key, so that a server never stores the data of another branch.</param>
/// <param name="Sequence">What the branch sends as its known sequence the next time.</param>
/// <param name="HasMore">True when the next page can be requested at once.</param>
public sealed record ChangesResponse<T>(Guid BranchId, long Sequence, bool HasMore, IReadOnlyList<T> Items);
