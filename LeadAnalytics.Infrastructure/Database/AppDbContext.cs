using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Domain.Integrations;
using LeadAnalytics.Domain.Leads;
using Microsoft.EntityFrameworkCore;

namespace LeadAnalytics.Infrastructure.Database;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<BitrixSyncState> BitrixSyncStates => Set<BitrixSyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
