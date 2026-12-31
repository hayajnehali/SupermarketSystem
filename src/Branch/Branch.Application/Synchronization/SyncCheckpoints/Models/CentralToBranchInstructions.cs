using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>
/// تعليمات نسخ نوع واحد من المركز إلى الفرع: كيف نسأل المركز، وكيف نجد السجل في الفرع أو نضيفه أو نحدّثه. النسخ نفسه في CentralToBranchSync.
/// </summary>
public sealed record CentralToBranchInstructions<TCentral, TBranch>(
    string StreamName,
    Func<ChangesRequest, CancellationToken, Task<Result<ChangesResponse<TCentral>>>> AskCentral,
    Func<TCentral, Guid> GetRecordId,
    Func<IReadOnlyCollection<Guid>, CancellationToken, Task<IReadOnlyDictionary<Guid, TBranch>>> FindInBranch,
    Func<TCentral, TBranch> CreateForBranch,
    Action<TBranch, TCentral> UpdateInBranch,
    Action<TBranch> AddToBranch)
    where TBranch : class;
