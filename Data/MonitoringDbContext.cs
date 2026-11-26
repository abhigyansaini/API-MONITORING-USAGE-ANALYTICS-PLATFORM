
using ApiMonitor.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiMonitor.Api.Data;

public class MonitoringDbContext : DbContext
{
    public MonitoringDbContext(
        DbContextOptions<MonitoringDbContext> options)
        : base(options)
    {
    }

    public DbSet<RequestMetric> RequestMetrics => Set<RequestMetric>();
}
