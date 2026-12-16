using Central.Domain.Online;
using Xunit;

namespace Central.Domain.UnitTests.Online;

/// <summary>
/// اختبارات دورة عربة التسوق وتعديلها قبل تحويلها إلى طلب.
/// </summary>
public sealed class CartTests
{
    [Fact]
    public void Cart_AllowsEditsBeforeConversionAndLocksAfterConversion()
    {
        var now = DateTime.UtcNow;
        var cart = Cart.Create(Guid.NewGuid(), now);
        var line = cart.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, now);
        cart.SelectBranch(Guid.NewGuid(), now.AddMinutes(1));
        cart.ChangeLineQuantity(line.Id, 3m, now.AddMinutes(2));
        Assert.Equal(3m, Assert.Single(cart.GetLines()).Quantity);

        cart.MarkConvertedToOrder(now.AddMinutes(3));
        Assert.Equal(CartStatus.ConvertedToOrder, cart.Status);
        Assert.Throws<InvalidOperationException>(() => cart.RemoveLine(line.Id, now.AddMinutes(4)));
    }

    [Fact]
    public void Cart_RequiresPositiveLinesAndValidTimestamps()
    {
        var now = DateTime.UtcNow;
        var cart = Cart.Create(Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => cart.MarkConvertedToOrder(now));
        Assert.Throws<ArgumentOutOfRangeException>(() => cart.AddLine(Guid.NewGuid(), Guid.NewGuid(), 0m, now));
        Assert.Throws<ArgumentException>(() => cart.SelectBranch(Guid.NewGuid(), now.ToLocalTime()));
    }
}
