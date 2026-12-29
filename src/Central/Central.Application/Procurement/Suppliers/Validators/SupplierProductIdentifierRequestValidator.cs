using Central.Application.Procurement.Suppliers.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص رمز المنتج وباركوده لدى المورد مبكراً؛ يبقى تفرّدهما في الخدمة وقاعدة البيانات.
/// </summary>
public sealed class SupplierProductIdentifierRequestValidator : AbstractValidator<SupplierProductIdentifierRequest>
{
    public SupplierProductIdentifierRequestValidator()
    {
        RuleFor(x => x.ProductUnitId).NotEqual(Guid.Empty);
        RuleFor(x => x.SupplierProductCode).NotEmpty().When(x => x.SupplierProductCode is not null).MaximumLength(80);
        RuleFor(x => x.SupplierBarcode).NotEmpty().When(x => x.SupplierBarcode is not null).MaximumLength(64);
        RuleFor(x => x).Must(x => x.SupplierProductCode is not null || x.SupplierBarcode is not null)
            .WithMessageKey("Supplier.IdentifierRequired", "At least one supplier product code or barcode is required.");
    }
}
