using Microsoft.AspNetCore.Http;
using Supermarket.BuildingBlocks.Operations;

namespace Central.Infrastructure.Execution;

/// <summary>
/// ينشئ سياقاً للعملية الحالية يتضمن OperationId وCorrelationId ومعرّف الجهاز، ويولّد المعرّفات عند غياب قيم GUID صالحة في ترويسات الطلب.
/// </summary>
public sealed class HttpOperationContext : IOperationContext
{
    public HttpOperationContext(IHttpContextAccessor httpContextAccessor)
    {
        var httpContext = httpContextAccessor.HttpContext;

        OperationId = ReadGuidHeader(httpContext, "X-Operation-Id") ?? Guid.NewGuid();
        CorrelationId = ReadGuidHeader(httpContext, "X-Correlation-Id") ?? OperationId;
        DeviceId = httpContext?.User?.Identity?.IsAuthenticated == true
            ? httpContext.User.FindFirst("device_id")?.Value
            : null;
    }

    public Guid OperationId { get; }
    public Guid CorrelationId { get; }
    public string? DeviceId { get; }

    private static Guid? ReadGuidHeader(HttpContext? context, string headerName)
    {
        if (context is null || !context.Request.Headers.TryGetValue(headerName, out var values))
            return null;

        return Guid.TryParse(values.ToString(), out var id) ? id : null;
    }
}
