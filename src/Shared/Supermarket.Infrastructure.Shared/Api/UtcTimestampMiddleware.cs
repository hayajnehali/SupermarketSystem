using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Routing;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// يرفض قبل الوصول إلى Controllers كل طلب يحمل وقتاً ليس بتوقيت UTC، في JSON أو في رابط الطلب.
/// </summary>
/// <remarks>
/// A middleware does not know the request types, so it recognizes a timestamp by its name: every one ends with "Utc".
/// Values that are not timestamps at all pass through; model binding rejects them with its own message.
/// </remarks>
internal sealed class UtcTimestampMiddleware(RequestDelegate next)
{
    private const string NameSuffix = "Utc";

    public async Task InvokeAsync(HttpContext context)
    {
        var fields = new List<string>();
        foreach (var (name, values) in context.Request.Query)
        {
            if (IsTimestampName(name) && values.Any(IsNotUtc))
                fields.Add(name);
        }

        if (IsJson(context.Request))
            await CollectNonUtcFieldsFromBodyAsync(context, fields);

        if (fields.Count == 0)
        {
            await next(context);
            return;
        }

        var response = ApiErrorResponses.FromErrors(context, StatusCodes.Status400BadRequest,
            [.. fields.Select(x => Error.Validation(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", x))]);
        await response.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
    }

    private static async Task CollectNonUtcFieldsFromBodyAsync(HttpContext context, List<string> fields)
    {
        // The controller reads the same body again.
        context.Request.EnableBuffering();
        try
        {
            await using var utf8 = Encoding.CreateTranscodingStream(
                context.Request.Body, GetEncoding(context.Request), Encoding.UTF8, leaveOpen: true);
            using var body = await JsonDocument.ParseAsync(
                utf8, cancellationToken: context.RequestAborted);
            CollectNonUtcFields(body.RootElement, string.Empty, fields);
        }
        catch (JsonException)
        {
            // Model binding reports an unreadable body with the position of the mistake.
        }

        context.Request.Body.Position = 0;
    }

    // The same types and encodings that the JSON input formatter of MVC reads; HasJsonContentType omits text/json.
    private static bool IsJson(HttpRequest request)
        => request.HasJsonContentType()
            || (request.ContentType is { } type && new MediaType(type).IsSubsetOf(new MediaType("text/json")));

    private static Encoding GetEncoding(HttpRequest request)
        => new MediaType(request.ContentType!).Encoding ?? Encoding.UTF8;

    private static void CollectNonUtcFields(JsonElement element, string path, List<string> fields)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                var propertyPath = path.Length == 0 ? property.Name : $"{path}.{property.Name}";
                if (IsTimestampName(property.Name) && IsNotUtc(property.Value))
                    fields.Add(propertyPath);
                else
                    CollectNonUtcFields(property.Value, propertyPath, fields);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
                CollectNonUtcFields(item, $"{path}[{index++}]", fields);
        }
    }

    private static bool IsTimestampName(string name) => name.EndsWith(NameSuffix, StringComparison.OrdinalIgnoreCase);

    private static bool IsNotUtc(JsonElement value)
        => value.ValueKind == JsonValueKind.String
            && value.TryGetDateTime(out var time) && time.Kind != DateTimeKind.Utc;

    private static bool IsNotUtc(string? value)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
            && time.Kind != DateTimeKind.Utc;
}

/// <summary>
/// يضيف فحص توقيت UTC إلى مسار الطلبات في المركز والفرع.
/// </summary>
public static class UtcTimestampExtensions
{
    /// <summary>Place it after authorization, so that the body of a rejected caller is never read.</summary>
    public static void UseUtcTimestamps(this WebApplication app) => app.UseMiddleware<UtcTimestampMiddleware>();
}
