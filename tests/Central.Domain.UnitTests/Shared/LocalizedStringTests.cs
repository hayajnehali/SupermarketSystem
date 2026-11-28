using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.UnitTests.Shared;

public sealed class LocalizedStringTests
{
    [Fact]
    public void Constructor_WithBothValues_SetsArabicAndEnglish()
    {
        var value = new LocalizedString("تفاح", "Apples");

        Assert.Equal("تفاح", value.Arabic);
        Assert.Equal("Apples", value.English);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithMissingArabic_Throws(string? arabic)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new LocalizedString(arabic!, "Apples"));

        Assert.Equal("arabic", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithMissingEnglish_Throws(string? english)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new LocalizedString("تفاح", english!));

        Assert.Equal("english", exception.ParamName);
    }

    [Fact]
    public void Equality_IsBasedOnBothValues()
    {
        var first = new LocalizedString("تفاح", "Apples");
        var same = new LocalizedString("تفاح", "Apples");
        var different = new LocalizedString("تفاحة", "Apples");

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, different);
    }

    [Fact]
    public void Constructor_DoesNotSilentlyTrimValues()
    {
        var value = new LocalizedString(" تفاح ", " Apples ");

        Assert.Equal(" تفاح ", value.Arabic);
        Assert.Equal(" Apples ", value.English);
    }
}
