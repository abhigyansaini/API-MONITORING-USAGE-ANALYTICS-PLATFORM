namespace ApiMonitor.Api.Models;

public class RequestMetric
{
    public int Id { get; set; }

    public string Method { get; set; } = string.Empty;

    public string Endpoint { get; set; } = string.Empty;

    public int StatusCode { get; set; }

    public double DurationMs { get; set; }

    public DateTime TimestampUtc { get; set; }
}

