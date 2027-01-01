using Supermarket.Application.Shared.Abstractions;

namespace Branch.Application.Abstractions;

/// <summary>
/// يلتزم بالتغييرات المتعقبة في سياق حفظ الفرع ضمن حدّ المعاملة الخاص بحالة استخدام واحدة.
/// </summary>
public interface IBranchUnitOfWork : IUnitOfWork
{
    /// <summary>Forgets everything that was loaded and staged, so that a use case can start again after a rejected save.</summary>
    void DiscardChanges();
}
