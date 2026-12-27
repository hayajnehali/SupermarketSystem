using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// يوحّد شكل JSON والأخطاء بين Central.Api وBranch.Api، بمعزل عن تسجيل Controllers.
/// </summary>
public static class ApiConventionExtensions
{
    // PostConfigure runs after the MVC defaults, so the order relative to AddControllers does not matter.
    public static IServiceCollection AddApiConventions(
        this IServiceCollection services, InputRejectionDescriber describeRejection)
    {
        services.AddSingleton(describeRejection);
        services.PostConfigure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = ApiErrorResponses.FromModelState;
            options.SuppressMapClientErrors = true;
        });
        services.PostConfigure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            // Serializer messages name internal .NET types.
            options.AllowInputFormatterExceptionMessages = false;
        });
        services.AddTransient<IPostConfigureOptions<MvcOptions>, ValueObjectInputFormatterSetup>();
        services.AddExceptionHandler<ApiExceptionHandler>();
        return services;
    }

    /// <summary>Gives exceptions and bodiless failures such as 401, 403 and 404 the shared envelope.</summary>
    public static void UseApiErrorResponses(this WebApplication app)
    {
        app.UseExceptionHandler(_ => { });
        app.UseStatusCodePages(context => ApiErrorResponses.WriteAsync(context.HttpContext));
    }
}
