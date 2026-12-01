using LeadAnalytics.Domain.Integrations;
using LeadAnalytics.Domain.Leads;
using Microsoft.EntityFrameworkCore;

namespace LeadAnalytics.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Lead> Leads { get; }
    DbSet<BitrixSyncState> BitrixSyncStates { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
