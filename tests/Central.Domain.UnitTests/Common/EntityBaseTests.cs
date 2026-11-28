using Central.Domain.Common;
using Xunit;

namespace Central.Domain.UnitTests.Common;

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
    public void EntityBase_RejectsEmptyExplicitIdentity()
        => Assert.Throws<ArgumentException>(() => new TestEntity(Guid.Empty));

    [Fact]
    public void Entities_WithSameConcreteTypeAndId_AreEqual()
    {
        var id = Guid.NewGuid();
        var first = new TestEntity(id);
        var second = new TestEntity(id);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Entities_WithDifferentIds_AreNotEqual()
        => Assert.NotEqual(new TestEntity(), new TestEntity());

    [Fact]
    public void Entities_WithSameIdButDifferentConcreteTypes_AreNotEqual()
    {
        var id = Guid.NewGuid();
        Assert.NotEqual(new TestEntity(id), new OtherTestEntity(id));
    }

    private sealed class TestEntity(Guid id) : EntityBase(id)
    {
        public TestEntity() : this(Guid.NewGuid()) { }
    }

    private sealed class OtherTestEntity(Guid id) : EntityBase(id) { }
}
