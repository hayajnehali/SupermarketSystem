using Supermarket.Application.Shared.Validation;
using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص مدخلات تعديل المنتج مبكراً؛ يبقى فحص التصنيف في الخدمة لأنه يحتاج قاعدة البيانات.
/// </summary>
public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(200);
        RuleFor(x => x.Description).MaxLengthPerLanguage(2000);
        RuleFor(x => x.CategoryId).NotEmpty();
    }
}
