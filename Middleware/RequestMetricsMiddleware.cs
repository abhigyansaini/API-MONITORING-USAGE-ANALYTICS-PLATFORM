
using System.Diagnostics;
using ApiMonitor.Api.Data;
using ApiMonitor.Api.Models;

namespace ApiMonitor.Api.Middleware;

public class RequestMetricsMiddleware
{
    private readonly RequestDelegate _next;

    public RequestMetricsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        MonitoringDbContext dbContext)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var metric = new RequestMetric
            {
                Method = context.Request.Method,
                Endpoint = context.Request.Path.Value ?? "/",
                StatusCode = context.Response.StatusCode,
                DurationMs = stopwatch.Elapsed.TotalMilliseconds,
                TimestampUtc = DateTime.UtcNow
            };

            dbContext.RequestMetrics.Add(metric);
            await dbContext.SaveChangesAsync();
        }
    }
}
