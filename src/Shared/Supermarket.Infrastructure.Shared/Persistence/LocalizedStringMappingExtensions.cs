using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Domain.Shared.ValueObjects;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يوحّد ضبط الطول الأقصى للنص العربي والإنجليزي معاً في إعدادات الكيانات.
/// </summary>
public static class LocalizedStringMappingExtensions
{
    public static void HasMaxLength(this ComplexPropertyBuilder<LocalizedString> builder, int maxLength)
    {
        builder.Property(x => x.Arabic).HasMaxLength(maxLength);
        builder.Property(x => x.English).HasMaxLength(maxLength);
    }
}
