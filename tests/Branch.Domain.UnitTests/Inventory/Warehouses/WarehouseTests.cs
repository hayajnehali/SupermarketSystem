using Branch.Domain.Inventory.Warehouses;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Warehouses;

/// <summary>
/// يختبر قواعد Aggregate المستودع ومواقع التخزين التابعة له، بما فيها الملكية والتعطيل والتحقق من المدخلات.
/// </summary>
public sealed class WarehouseTests
{
    [Fact]
    public void Create_ShouldGenerateGuidAndPreserveProvidedValues()
    {
        var warehouse = Warehouse.Create("Main-01", "Main warehouse", isDefault: true);

        Assert.NotEqual(Guid.Empty, warehouse.Id);
        Assert.Equal("Main-01", warehouse.Code);
        Assert.Equal("Main warehouse", warehouse.Name);
        Assert.True(warehouse.IsDefault);
        Assert.True(warehouse.IsActive);
    }

    [Fact]
    public void AddLocation_ShouldCreateLocationOwnedByWarehouse()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");

        var locationId = warehouse.AddLocation(
            "FLOOR-01",
            "Sales floor",
            WarehouseLocationType.SalesFloor,
            isSellableLocation: true);

        var location = Assert.Single(warehouse.Locations);
        Assert.Equal(locationId, location.Id);
        Assert.Equal(warehouse.Id, location.WarehouseId);
        Assert.Equal("FLOOR-01", location.Code);
        Assert.True(location.IsSellableLocation);
    }

    [Fact]
    public void AddLocation_WithParent_ShouldRequireParentInSameAggregate()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        var parentId = warehouse.AddLocation(
            "BACK",
            "Backroom",
            WarehouseLocationType.Backroom,
            isSellableLocation: false);

        var childId = warehouse.AddLocation(
            "RACK-01",
            "Rack 01",
            WarehouseLocationType.Other,
            isSellableLocation: false,
            parentLocationId: parentId);

        var child = warehouse.Locations.Single(x => x.Id == childId);
        Assert.Equal(parentId, child.ParentLocationId);
    }

    [Fact]
    public void AddLocation_WithUnknownParent_ShouldThrow()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");

        Assert.Throws<InvalidOperationException>(() => warehouse.AddLocation(
            "RACK-01",
            "Rack 01",
            WarehouseLocationType.Other,
            isSellableLocation: false,
            parentLocationId: Guid.NewGuid()));
    }

    [Fact]
    public void DeactivateLocation_ShouldRetainLocationAsInactive()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        var locationId = warehouse.AddLocation(
            "BACK",
            "Backroom",
            WarehouseLocationType.Backroom,
            isSellableLocation: false);

        warehouse.DeactivateLocation(locationId);

        var location = Assert.Single(warehouse.Locations);
        Assert.False(location.IsActive);
    }

    [Fact]
    public void DeactivateWarehouse_ShouldPreventFurtherChanges()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        warehouse.Deactivate();

        Assert.False(warehouse.IsActive);
        Assert.Throws<InvalidOperationException>(() => warehouse.AddLocation(
            "BACK",
            "Backroom",
            WarehouseLocationType.Backroom,
            isSellableLocation: false));
    }

    [Theory]
    [InlineData("", "Main")]
    [InlineData("MAIN", "")]
    public void Create_WithRequiredValueMissing_ShouldThrow(string code, string name)
    {
        Assert.Throws<ArgumentException>(() => Warehouse.Create(code, name));
    }
}
