using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Validation;

/// <summary>
/// نقطة واحدة للتحقق من مدخلات أي Request؛ تجد الـ Validator المسجّل لنوعه وتحوّل الرفض إلى Result.
/// </summary>
public sealed class RequestValidator(IServiceProvider services)
{
    /// <summary>Throws InvalidOperationException when no validator is registered for the request type.</summary>
    public async Task<Result> CheckAsync<T>(T request, CancellationToken cancellationToken)
    {
        var validation = await services.GetRequiredService<IValidator<T>>().ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? Result.Success()
            : Result.Failure([.. validation.Errors.Select(x => Error.Validation(x.ErrorMessage, x.PropertyName))]);
    }
}
