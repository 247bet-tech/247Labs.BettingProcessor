using Microsoft.AspNetCore.Http.Features;
using Serilog.Context;
using System.Diagnostics;

namespace ServiceTemplate.Middleware;

public class RequestContextEnricher(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        Activity? activity = Activity.Current ?? ctx.Features.Get<IHttpActivityFeature>()?.Activity;

        using (LogContext.PushProperty("TraceId", activity?.TraceId.ToString() ?? ctx.TraceIdentifier))
        using (LogContext.PushProperty("SpanId", activity?.SpanId.ToString()))
        using (LogContext.PushProperty("RequestId", ctx.TraceIdentifier))
        using (LogContext.PushProperty("RequestPath", ctx.Request.Path.Value))
        using (LogContext.PushProperty("RequestMethod", ctx.Request.Method))
        using (LogContext.PushProperty("ClientIp", ctx.Connection.RemoteIpAddress?.ToString()))
        using (LogContext.PushProperty("UserAgent", ctx.Request.Headers.UserAgent.ToString()))
        {
            string? userId = ctx.User?.FindFirst("sub")?.Value
                          ?? ctx.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            using (LogContext.PushProperty("UserId", userId))
            {
                await next(ctx);
            }
        }
    }
}
