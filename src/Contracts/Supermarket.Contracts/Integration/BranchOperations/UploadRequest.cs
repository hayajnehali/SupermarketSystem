namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>
/// سجلات حدثت في الفرع أو تغيّرت؛ كل سجل يأتي كاملاً، فإرساله مرتين لا يكرر أثره.
/// </summary>
public sealed record UploadRequest<T>(IReadOnlyList<T> Items);
