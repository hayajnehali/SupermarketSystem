using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.Infrastructure.Shared.Localization;

/// <summary>
/// يضبط لغتي API المدعومتين ومصادر الرسائل، بطريقة واحدة للمركز والفرع (TD-57).
/// </summary>
public static class ApiLocalizationExtensions
{
    internal const string Arabic = "ar";
    internal const string English = "en";

    /// <param name="services">The host services.</param>
    /// <param name="moduleMessages">The message types of the host's modules; the shared messages are always included.</param>
    public static IServiceCollection AddApiLocalization(this IServiceCollection services, params Type[] moduleMessages)
    {
        services.AddLocalization();
        services.AddSingleton(provider => ActivatorUtilities.CreateInstance<ApiMessages>(
            provider, (IReadOnlyList<Type>)[typeof(SharedMessages), .. moduleMessages]));
        services.AddOptions<MvcOptions>().PostConfigure<ApiMessages>(UseMessages);
        services.PostConfigure<MvcDataAnnotationsLocalizationOptions>(options =>
            options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedMessages)));
        return services;
    }

    /// <summary>
    /// Selects the language from Accept-Language only, with Arabic as the fallback. Call it before
    /// UseApiErrorResponses, or error responses lose the language.
    /// </summary>
    public static void UseApiLocalization(this WebApplication app)
    {
        app.Services.GetRequiredService<ApiMessages>().EnsureComplete();
        app.UseRequestLocalization(new RequestLocalizationOptions
        {
            // Only the message language changes: numbers and dates are read and written the same way for everyone.
            DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, new CultureInfo(Arabic)),
            SupportedCultures = [CultureInfo.InvariantCulture],
            SupportedUICultures = [new CultureInfo(Arabic), new CultureInfo(English)],
            RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()],
            ApplyCurrentCultureToResponseHeaders = true
        });
    }

    private static void UseMessages(MvcOptions options, ApiMessages messages)
    {
        // The Application validators check required values; the implicit check has no translatable message.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        var binding = options.ModelBindingMessageProvider;
        string Invalid() => messages.Get(ValidationMessageKeys.InvalidValue);
        string Required() => messages.Get(ValidationMessageKeys.Required);
        binding.SetAttemptedValueIsInvalidAccessor((_, _) => Invalid());
        binding.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => Invalid());
        binding.SetUnknownValueIsInvalidAccessor(_ => Invalid());
        binding.SetNonPropertyUnknownValueIsInvalidAccessor(Invalid);
        binding.SetValueIsInvalidAccessor(_ => Invalid());
        binding.SetValueMustBeANumberAccessor(_ => Invalid());
        binding.SetNonPropertyValueMustBeANumberAccessor(Invalid);
        binding.SetValueMustNotBeNullAccessor(_ => Required());
        binding.SetMissingBindRequiredValueAccessor(_ => Required());
        binding.SetMissingKeyOrValueAccessor(Required);
        binding.SetMissingRequestBodyRequiredValueAccessor(() => messages.Get(ValidationMessageKeys.BodyRequired));
    }
}
