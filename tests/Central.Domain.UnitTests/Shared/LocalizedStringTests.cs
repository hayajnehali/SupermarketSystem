using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.Shared;

/// <summary>
/// اختبارات وحدة تتحقق من إلزامية القيمتين العربية والإنجليزية، وثباتهما دون قصّ تلقائي، وصحة المقارنة بالقيمة.
/// </summary>
public sealed class LocalizedStringTests
{
    [Fact]
    public void Constructor_should_preserve_both_values()
    {
        var value = new LocalizedString("تفاح", "Apples");

        Assert.Equal("تفاح", value.Arabic);
        Assert.Equal("Apples", value.English);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Constructor_should_reject_missing_arabic_value(string? arabic)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new LocalizedString(arabic!, "Apples"));

        Assert.Equal("arabic", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Constructor_should_reject_missing_english_value(string? english)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new LocalizedString("تفاح", english!));

        Assert.Equal("english", exception.ParamName);
    }

    [Fact]
    public void Equality_should_compare_both_values_by_ordinal_value()
    {
        var first = new LocalizedString("تفاح", "Apples");
        var equal = new LocalizedString("تفاح", "Apples");
        var different = new LocalizedString("تفاح", "apples");

        Assert.Equal(first, equal);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(first, different);
    }

    [Fact]
    public void Constructor_should_not_silently_trim_values()
    {
        var value = new LocalizedString(" تفاح ", " Apples ");

        Assert.Equal(" تفاح ", value.Arabic);
        Assert.Equal(" Apples ", value.English);
    }
}
