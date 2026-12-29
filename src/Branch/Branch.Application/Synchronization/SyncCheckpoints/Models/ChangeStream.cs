using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>
/// يصف مسار مزامنة واحد: من أين تأتي سجلاته، وكيف يُضاف كل سجل أو يُحدَّث. يبقى الاستلام نفسه في ChangeReceiver.
/// </summary>
public sealed record ChangeStream<TItem, TRoot>(
    string Name,
    Func<ChangesRequest, CancellationToken, Task<Result<ChangesResponse<TItem>>>> Request,
    Func<TItem, Guid> RecordId,
    Func<IReadOnlyCollection<Guid>, CancellationToken, Task<IReadOnlyDictionary<Guid, TRoot>>> Load,
    Func<TItem, TRoot> Create,
    Action<TRoot, TItem> Update,
    Action<TRoot> Add)
    where TRoot : class;
