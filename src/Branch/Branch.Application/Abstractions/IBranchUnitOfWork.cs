using Supermarket.Application.Shared.Abstractions;

namespace Branch.Application.Abstractions;

/// <summary>
/// يلتزم بالتغييرات المتعقبة في سياق حفظ الفرع ضمن حدّ المعاملة الخاص بحالة استخدام واحدة.
/// </summary>
public interface IBranchUnitOfWork : IUnitOfWork;
