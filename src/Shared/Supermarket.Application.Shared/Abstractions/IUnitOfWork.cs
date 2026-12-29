namespace Supermarket.Application.Shared.Abstractions;

/// <summary>
/// حد الحفظ الوحيد لحالة الاستخدام؛ لكل من المركز والفرع عقده الذي يرث هذا، فلا يُحقن أحدهما مكان الآخر.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
