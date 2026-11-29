using Supermarket.Domain.Shared.Entities;
using Xunit;

namespace Central.Domain.UnitTests.Common;

/// <summary>
/// اختبارات وحدة تتحقق من توليد Guid v4 للكيانات ومن قواعد المساواة بين الكيانات حسب النوع والمعرّف.
/// </summary>
public sealed class EntityBaseTests
{
    [Fact]
    public void NewEntity_GeneratesNonEmptyGuidV4()
    {
        var entity = new TestEntity();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(4, Convert.ToInt32(entity.Id.ToString("N")[12].ToString(), 16));
    }

    [Fact]
    public void Entities_WithSameConcreteTypeAndId_AreEqual()
    {
        var id = Guid.NewGuid();
        var first = new TestEntity();
        var second = new TestEntity();
        SetIdentity(first, id);
        SetIdentity(second, id);

        Assert.True(first.Equals(second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Entities_WithDifferentIds_AreNotEqual()
        => Assert.False(new TestEntity().Equals(new TestEntity()));

    [Fact]
    public void Entities_WithSameIdButDifferentConcreteTypes_AreNotEqual()
    {
        var id = Guid.NewGuid();
        var first = new TestEntity();
        var second = new OtherTestEntity();
        SetIdentity(first, id);
        SetIdentity(second, id);

        Assert.False(first.Equals(second));
    }

    private static void SetIdentity(EntityBase entity, Guid id)
        => typeof(EntityBase).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

/// <summary>
/// كيان تجريبي بسيط يُستخدم للتحقق من سلوك EntityBase داخل الاختبارات.
/// </summary>
    private sealed class TestEntity : EntityBase { }
/// <summary>
/// نوع كيان تجريبي مختلف لإثبات أن الكيانات ذات الأنواع المختلفة لا تتساوى حتى عند تطابق المعرّف.
/// </summary>
    private sealed class OtherTestEntity : EntityBase { }
}
