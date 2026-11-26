
using ApiMonitor.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiMonitor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetricsController : ControllerBase
{
    private readonly MonitoringDbContext _dbContext;

    public MetricsController(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }


    [HttpGet("recent")]
    public async Task<IActionResult> GetRecentMetrics(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(
                "Page must be at least 1, and pageSize must be between 1 and 100.");
        }

        var query = _dbContext.RequestMetrics
            .OrderByDescending(m => m.TimestampUtc);

        var totalRecords = await query.CountAsync();

        var metrics = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize),
            Data = metrics
        });
    }


    
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var metrics = _dbContext.RequestMetrics.AsQueryable();

        var totalRequests = await metrics.CountAsync();

        var successfulRequests = await metrics
            .CountAsync(m => m.StatusCode >= 200 && m.StatusCode < 400);

        var failedRequests = await metrics
            .CountAsync(m => m.StatusCode >= 400);

        var averageResponseTime = totalRequests == 0
            ? 0
            : await metrics.AverageAsync(m => m.DurationMs);

        return Ok(new
        {
            TotalRequests = totalRequests,
            SuccessfulRequests = successfulRequests,
            FailedRequests = failedRequests,
            AverageResponseTimeMs = Math.Round(averageResponseTime, 2)
        });
    }


    [HttpGet("filter")]
    public async Task<IActionResult> FilterMetrics(
        [FromQuery] string? method,
        [FromQuery] int? statusCode,
        [FromQuery] string? endpoint)
    {
        var query = _dbContext.RequestMetrics.AsQueryable();

        if (!string.IsNullOrWhiteSpace(method))
        {
            query = query.Where(m =>
                m.Method == method.ToUpper());
        }

        if (statusCode.HasValue)
        {
            query = query.Where(m =>
                m.StatusCode == statusCode.Value);
        }

        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            query = query.Where(m =>
                m.Endpoint.Contains(endpoint));
        }

        var results = await query
            .OrderByDescending(m => m.TimestampUtc)
            .Take(100)
            .ToListAsync();

        return Ok(results);
    }

    
    [HttpGet("by-endpoint")]
    public async Task<IActionResult> GetRequestsByEndpoint()
    {
        var results = await _dbContext.RequestMetrics
            .GroupBy(m => m.Endpoint)
            .Select(g => new
            {
                Endpoint = g.Key,
                RequestCount = g.Count(),
                AverageResponseTimeMs =
                    Math.Round(g.Average(m => m.DurationMs), 2)
            })
            .OrderByDescending(x => x.RequestCount)
            .ToListAsync();

        return Ok(results);
    }

    
    [HttpGet("errors-by-endpoint")]
    public async Task<IActionResult> GetErrorsByEndpoint()
    {
        var results = await _dbContext.RequestMetrics
            .GroupBy(m => m.Endpoint)
            .Select(g => new
            {
                Endpoint = g.Key,
                TotalRequests = g.Count(),
                ErrorCount = g.Count(m => m.StatusCode >= 400),
                ErrorRatePercentage = Math.Round(
                    g.Count(m => m.StatusCode >= 400) * 100.0
                    / g.Count(), 2)
            })
            .OrderByDescending(x => x.ErrorRatePercentage)
            .ToListAsync();

        return Ok(results);
    }

    
    [HttpGet("by-status-code")]
    public async Task<IActionResult> GetRequestsByStatusCode()
    {
        var results = await _dbContext.RequestMetrics
            .GroupBy(m => m.StatusCode)
            .Select(g => new
            {
                StatusCode = g.Key,
                RequestCount = g.Count()
            })
            .OrderBy(x => x.StatusCode)
            .ToListAsync();

        return Ok(results);
    }

    
    [HttpGet("by-date")]
    public async Task<IActionResult> GetMetricsByDate(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        if (startDate > endDate)
        {
            return BadRequest(
                "Start date must be earlier than or equal to end date.");
        }

        var startUtc = startDate.Kind == DateTimeKind.Utc
            ? startDate
            : startDate.ToUniversalTime();

        var endUtc = endDate.Kind == DateTimeKind.Utc
            ? endDate
            : endDate.ToUniversalTime();

        var query = _dbContext.RequestMetrics
            .Where(m => m.TimestampUtc >= startUtc
                    && m.TimestampUtc <= endUtc);

        var totalRequests = await query.CountAsync();

        var averageResponseTime = totalRequests == 0
            ? 0
            : await query.AverageAsync(m => m.DurationMs);

        var errorCount = await query.CountAsync(
            m => m.StatusCode >= 400);

        return Ok(new
        {
            StartDateUtc = startUtc,
            EndDateUtc = endUtc,
            TotalRequests = totalRequests,
            ErrorCount = errorCount,
            AverageResponseTimeMs =
                Math.Round(averageResponseTime, 2)
        });
    }

    
    [HttpGet("slow-requests")]
    public async Task<IActionResult> GetSlowRequests(
        [FromQuery] double thresholdMs = 100)
    {
        if (thresholdMs < 0)
        {
            return BadRequest(
                "Threshold must be greater than or equal to zero.");
        }

        var results = await _dbContext.RequestMetrics
            .Where(m => m.DurationMs > thresholdMs)
            .OrderByDescending(m => m.DurationMs)
            .Take(100)
            .ToListAsync();

        return Ok(results);
    }

    
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var query = _dbContext.RequestMetrics.AsQueryable();

        var totalRequests = await query.CountAsync();

        var successfulRequests = await query.CountAsync(
            m => m.StatusCode >= 200 && m.StatusCode < 400);

        var failedRequests = await query.CountAsync(
            m => m.StatusCode >= 400);

        var averageResponseTime = totalRequests == 0
            ? 0
            : await query.AverageAsync(m => m.DurationMs);

        var slowRequests = await query.CountAsync(
            m => m.DurationMs > 100);

        var latestRequest = await query
            .OrderByDescending(m => m.TimestampUtc)
            .Select(m => (DateTime?)m.TimestampUtc)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            TotalRequests = totalRequests,
            SuccessfulRequests = successfulRequests,
            FailedRequests = failedRequests,
            ErrorRatePercentage = totalRequests == 0
                ? 0
                : Math.Round(failedRequests * 100.0 / totalRequests, 2),
            AverageResponseTimeMs = Math.Round(averageResponseTime, 2),
            SlowRequests = slowRequests,
            LatestRequestUtc = latestRequest
        });
    }


}
